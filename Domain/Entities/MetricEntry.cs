namespace eventsynс.Domain.Entities;

public enum MetricAction
{
    InvitationOpened,
    JoinedEvent,
    ChecklistAssigned,
    ActivityCreated,
    ActivityJoined,
    RideCreated,
    RideJoined,
    PaymentMarked,
    PaymentDue,
    PaymentCompleted,
    ReminderDelivered,
    CollectionOpened
}

public sealed class MetricEntry
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid EventId { get; init; }
    public Guid UserId { get; init; }
    public MetricAction Action { get; init; }
    public DateTime At { get; init; } = DateTime.UtcNow;
    public Guid? VisitId { get; set; }
}
