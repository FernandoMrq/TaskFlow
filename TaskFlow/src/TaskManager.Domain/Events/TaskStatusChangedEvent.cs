namespace TaskManager.Domain;

public sealed record TaskStatusChangedEvent(
    Guid TaskId,
    Guid UserId,
    string PreviousStatus,
    string NewStatus,
    DateTimeOffset OccurredOn)
    : DomainEvent(OccurredOn);
