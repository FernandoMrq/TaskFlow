namespace TaskManager.Domain;

public sealed record UserCreatedEvent(Guid UserId, string Email, DateTimeOffset OccurredOn)
    : DomainEvent(OccurredOn);
