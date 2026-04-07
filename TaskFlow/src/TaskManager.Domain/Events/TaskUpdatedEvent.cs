namespace TaskManager.Domain;

public sealed record TaskUpdatedEvent(Guid TaskId, Guid UserId, DateTimeOffset OccurredOn)
    : DomainEvent(OccurredOn);
