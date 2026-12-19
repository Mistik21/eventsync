namespace eventsynс.Domain.Entities;

public enum SurveyMetric { TimeSaved, WorkloadReduced, BeforeBooking }

public sealed class MetricSurvey
{
    public Guid Id { get; init; }
    public SurveyMetric Metric { get; init; }
    public DateTime Date { get; init; }
    public int Value { get; init; }
    public int? BeforeMinutes { get; init; }
    public Guid? EventId { get; init; }
}
