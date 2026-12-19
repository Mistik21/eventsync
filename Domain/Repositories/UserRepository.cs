using eventsynс.Domain.Entities;
using eventsynс.Domain.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace eventsynс.Domain.Repositories;

public class UserRepository : IUserRepository
{
    private readonly AppDbContext db;

    public UserRepository(AppDbContext db)
    {
        this.db = db;
    }

    public async Task<User> GetByIdAsync(Guid id)
    {
        return await db.Users.FindAsync(id)
            ?? throw new KeyNotFoundException();
    }

    public async Task<User> GetByTelegramIdAsync(long telegramId)
    {
        return await db.Users.FirstOrDefaultAsync(u => u.TelegramID == telegramId)
            ?? throw new KeyNotFoundException();
    }

    public async Task<Dictionary<long, List<PaymentReminder>>> ListDebtorsAsync()
    {
        var debtsByUser = (await db.Events
            .Select(e => new { e.Id, e.Title, e.Debts })
            .ToListAsync())
            .SelectMany(e => e.Debts,
                (e, debt) => new PaymentReminder(e.Id, debt.Key, e.Title, debt.Value))
            .Where(debt => debt.Amount > 0)
            .GroupBy(debt => debt.UserId)
            .ToDictionary(group => group.Key, group => group.ToList());

        if (debtsByUser.Count == 0) return [];
        var debtorIds = debtsByUser.Keys.ToArray();
        
        return await db.Users
            .Where(user => debtorIds.Contains(user.Id))
            .Select(user => new { user.Id, user.TelegramID })
            .ToDictionaryAsync(user => user.TelegramID, user => debtsByUser[user.Id]);
    }

    public async Task RecordDeliveredRemindersAsync(IEnumerable<PaymentReminder> reminders, DateTime deliveredAt)
    {
        var earliestStart = deliveredAt.AddDays(1);
        var latestStart = deliveredAt.AddDays(2);
        foreach (var reminder in reminders)
        {
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO "MetricEntries" ("Id", "EventId", "UserId", "Action", "At")
                SELECT {Guid.NewGuid()}, "Id", {reminder.UserId}, {(int)MetricAction.ReminderDelivered}, {deliveredAt}
                FROM "Events" WHERE "Id" = {reminder.EventId}
                    AND "EventStartTime" BETWEEN {earliestStart} AND {latestStart}
                FOR KEY SHARE
                """);
        }
    }

    public async Task<int> SavedAsync()
    {
        return await db.SaveChangesAsync();
    }

    public void Add(User user)
    {
        db.Users.Add(user);
    }
}
