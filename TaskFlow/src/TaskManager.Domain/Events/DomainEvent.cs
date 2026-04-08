namespace TaskManager.Domain;

/// <summary>
/// Something meaningful that happened in the domain, timestamped for ordering and auditing.
/// </summary>
/// <param name="OccurredOn">When the event was raised (typically UTC).</param>
public abstract record DomainEvent(DateTimeOffset OccurredOn);
