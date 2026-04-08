namespace TaskManager.Domain;

/// <summary>
/// Publishes a raised <see cref="DomainEvent"/> to one sink (SQL log, Orleans stream, etc.).
/// </summary>
public interface IDomainEventDispatcher
{
    Task DispatchAsync(DomainEvent domainEvent, CancellationToken cancellationToken = default);
}
