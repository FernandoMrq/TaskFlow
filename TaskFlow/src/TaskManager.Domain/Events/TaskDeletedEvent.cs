namespace TaskManager.Domain;

public sealed record TaskDeletedEvent(Guid TaskId, Guid UserId, DateTimeOffset OccurredOn)
    : DomainEvent(OccurredOn);
