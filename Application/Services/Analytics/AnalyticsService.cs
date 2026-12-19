using System.Data;
using eventsynс.Domain.Entities;
using eventsynс.Domain.Repositories;
using Microsoft.EntityFrameworkCore;

namespace eventsynс.Application.Services.Analytics;

public sealed class AnalyticsService(AppDbContext db)
{
    public async Task<AnalyticsReport> GetReportAsync(DateOnly? from, DateOnly? to, CancellationToken token)
    {
        var start = from?.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc) ?? DateTime.UnixEpoch;
        var end = to?.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc) ?? DateTime.UtcNow.AddYears(100);
        var now = DateTime.UtcNow;
        await using var snapshot = await db.Database.BeginTransactionAsync(IsolationLevel.RepeatableRead, token);
        var events = db.Events.AsNoTracking().Where(e => e.EventStartTime >= start && e.EventStartTime <= end);

        var rows = await events.Select(e => new Outing(
            e.Id, e.Organizer, e.EventStartTime, e.CollectionStatus, e.Participants.Count,
            e.EventLocation.Address.Trim() != "" || e.EventLocation.Coordinates.Trim() != "",
            e.Expenses.Sum(expense => (long)expense.Amount),
            e.Cars.Sum(car => (long)car.Passengers.Count),
            e.Cars.Sum(car => (long)car.MaxNumberSeats))).ToListAsync(token);
        var entries = (await db.MetricEntries.AsNoTracking()
            .Where(entry => events.Any(e => e.Id == entry.EventId)).ToListAsync(token)).ToLookup(entry => entry.EventId);
        var surveys = await db.MetricSurveys.AsNoTracking()
            .Where(survey => survey.EventId == null
                ? survey.Date >= start && survey.Date <= end
                : events.Any(e => e.Id == survey.EventId)).ToListAsync(token);
        await snapshot.CommitAsync(token);

        var timeAndWorkload = surveys.Where(survey => survey.EventId == null).ToList();
        var booking = surveys.Where(survey => survey.EventId.HasValue)
            .ToDictionary(survey => survey.EventId!.Value, survey => survey.Value);
        var outings = rows.Select(row => new OutingMetrics(row, entries[row.Id], now, booking.GetValueOrDefault(row.Id, -1)))
            .ToList();
        var outingsByMonth = outings.ToLookup(outing => MonthOf(outing.Event.Start));
        var surveysByMonth = timeAndWorkload.ToLookup(survey => MonthOf(survey.Date));
        var months = outingsByMonth.Select(group => group.Key).Union(surveysByMonth.Select(group => group.Key)).Order();
        var monthly = months.Select(month => new AnalyticsMonth(month,
            Summarize(outingsByMonth[month].ToList(), surveysByMonth[month].ToList()))).ToList();
        return new AnalyticsReport(Summarize(outings, timeAndWorkload), monthly);
    }

    public Task RecordInvitationAsync(Guid eventId, Guid userId, CancellationToken token) =>
        db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO "MetricEntries" ("Id", "EventId", "UserId", "Action", "At")
            SELECT {Guid.NewGuid()}, "Id", {userId}, {(int)MetricAction.InvitationOpened}, {DateTime.UtcNow}
            FROM "Events" WHERE "Id" = {eventId} AND "Organizer" <> {userId}
            FOR KEY SHARE
            ON CONFLICT DO NOTHING
            """, token);

    public async Task<bool> SaveSurveyAsync(MetricSurvey survey, CancellationToken token)
    {
        if (survey.EventId is { } eventId)
        {
            return await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO "MetricSurveys" ("Id", "Metric", "Date", "Value", "EventId")
                SELECT {survey.Id}, {(int)survey.Metric}, {survey.Date}, {survey.Value}, "Id"
                FROM "Events" WHERE "Id" = {eventId}
                FOR KEY SHARE
                ON CONFLICT ("EventId") DO UPDATE SET "Date" = EXCLUDED."Date", "Value" = EXCLUDED."Value"
                """, token) > 0;
        }

        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO "MetricSurveys" ("Id", "Metric", "Date", "Value", "BeforeMinutes")
            VALUES ({survey.Id}, {(int)survey.Metric}, {survey.Date}, {survey.Value}, {survey.BeforeMinutes})
            ON CONFLICT ("Id") DO NOTHING
            """, token);
        return true;
    }

    private static AnalyticsMetrics Summarize(List<OutingMetrics> outings, List<MetricSurvey> surveys)
    {
        var completed = outings.Where(outing => outing.Started).ToList();
        var knownCollectionOpening = completed.Where(outing => outing.OpenedEarly.HasValue).ToList();
        var financial = completed.Where(outing => outing.Due > 0).ToList();
        var ready = outings.Where(outing => outing.Event.HasLocation && outing.Event.Participants >= 8).ToList();
        var invited = outings.SelectMany(outing => outing.Invited).Distinct().Count();
        var returned = outings.SelectMany(outing => outing.Returned).Distinct().Count();
        var time = surveys.Where(survey => survey.Metric == SurveyMetric.TimeSaved).ToList();
        var workload = surveys.Where(survey => survey.Metric == SurveyMetric.WorkloadReduced).ToList();
        var bookings = ready.Where(outing => outing.Booking >= 0).ToList();

        return new AnalyticsMetrics(
            Average(time.Sum(response => 100m * (response.BeforeMinutes!.Value - response.Value) / response.BeforeMinutes.Value), time.Count),
            Percent(returned, invited),
            Percent(outings.Sum(outing => outing.ParticipantChecks), outings.Sum(outing => outing.Checks)),
            Percent(knownCollectionOpening.Count(outing => outing.OpenedEarly == true), knownCollectionOpening.Count),
            Percent(financial.Sum(outing => outing.PaidInTime), financial.Sum(outing => outing.Due)),
            Percent(financial.Sum(outing => outing.Reminded), financial.Sum(outing => outing.Event.Participants)),
            Percent(outings.Sum(outing => outing.OccupiedSeats), outings.Sum(outing => outing.Seats)),
            Average(workload.Sum(response => (decimal)response.Value), workload.Count),
            Average(completed.Sum(outing => (decimal)outing.Event.Expenses), completed.Count),
            new MetricValue(ready.Count, outings.Count),
            Percent(bookings.Count(outing => outing.Booking == 1), bookings.Count));
    }

    private static MetricValue Percent(long count, long sample) => Average(100m * count, sample);
    private static MetricValue Average(decimal total, long sample) =>
        new(sample == 0 ? null : decimal.Round(total / sample, 1), sample);
    private static DateOnly MonthOf(DateTime date) => new(date.Year, date.Month, 1);

    private sealed record Outing(Guid Id, Guid Organizer, DateTime Start, CollectionStatus CollectionStatus,
        int Participants, bool HasLocation, long Expenses, long OccupiedSeats, long Seats);

    private sealed class OutingMetrics
    {
        public Outing Event { get; }
        public bool Started { get; }
        public int Booking { get; }
        public Guid[] Invited { get; }
        public Guid[] Returned { get; }
        public long Checks { get; }
        public long ParticipantChecks { get; }
        public long OccupiedSeats => Event.OccupiedSeats;
        public long Seats => Event.Seats;
        public long Due { get; }
        public long PaidInTime { get; }
        public bool? OpenedEarly { get; }
        public long Reminded { get; }

        public OutingMetrics(Outing outing, IEnumerable<MetricEntry> entries, DateTime now, int booking)
        {
            Event = outing;
            Started = outing.Start <= now;
            Booking = booking;
            var actions = entries.ToLookup(entry => entry.Action);
            var invitations = actions[MetricAction.InvitationOpened].ToDictionary(entry => entry.UserId);
            Invited = invitations.Keys.ToArray();
            var engagement = entries.Where(entry => entry.VisitId.HasValue &&
                entry.Action is MetricAction.JoinedEvent or MetricAction.ChecklistAssigned or MetricAction.ActivityCreated
                    or MetricAction.ActivityJoined or MetricAction.RideCreated or MetricAction.RideJoined or MetricAction.PaymentMarked);
            Returned = engagement.Where(entry => invitations.TryGetValue(entry.UserId, out var invite) &&
                    entry.At >= invite.At)
                .GroupBy(entry => entry.UserId)
                .Where(group => group.Select(entry => entry.VisitId).Distinct().Skip(1).Any() &&
                    group.Select(entry => entry.Action).Distinct().Skip(1).Any())
                .Select(group => group.Key).ToArray();

            var checks = actions[MetricAction.ChecklistAssigned].ToList();
            Checks = checks.Count;
            ParticipantChecks = checks.Count(entry => entry.UserId != outing.Organizer);
            var dues = actions[MetricAction.PaymentDue];
            // Opening a collection recorded the initial dues before the dedicated metric existed.
            var openedAt = actions[MetricAction.CollectionOpened].Min(entry => (DateTime?)entry.At)
                ?? dues.Min(entry => (DateTime?)entry.At);
            if (openedAt is { } time)
                OpenedEarly = outing.Start - time >= TimeSpan.FromDays(2);
            else if (outing.CollectionStatus == CollectionStatus.NotStarted)
                OpenedEarly = false;

            var due = dues.Select(entry => entry.UserId).ToHashSet();
            var payments = actions[MetricAction.PaymentCompleted].Where(entry => due.Contains(entry.UserId))
                .GroupBy(entry => entry.UserId).Select(group => group.Min(entry => entry.At)).ToList();
            Due = due.Count;
            PaidInTime = payments.Count(at => at <= outing.Start);
            Reminded = actions[MetricAction.ReminderDelivered]
                .Select(entry => entry.UserId).Distinct().Count();
        }
    }
}

public sealed record MetricValue(decimal? Value, long Sample);
public sealed record AnalyticsMetrics(MetricValue TimeSaved, MetricValue RepeatParticipation, MetricValue ChecklistAutonomy,
    MetricValue EarlyCollection, MetricValue OnTimePayment, MetricValue Reminders, MetricValue SeatOccupancy,
    MetricValue WorkloadReduced, MetricValue AverageExpenses, MetricValue RentalReady, MetricValue BeforeBooking);
public sealed record AnalyticsMonth(DateOnly Month, AnalyticsMetrics Metrics);
public sealed record AnalyticsReport(AnalyticsMetrics Metrics, List<AnalyticsMonth> Monthly);
