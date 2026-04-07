namespace TaskManager.Domain;

public sealed record TaskCreatedEvent(Guid TaskId, Guid UserId, string Title, DateTimeOffset OccurredOn)
    : DomainEvent(OccurredOn);
