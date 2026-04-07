namespace TaskManager.Domain;

public abstract record DomainEvent(DateTimeOffset OccurredOn);
