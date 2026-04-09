using TaskManager.Domain;

namespace TaskManager.Infrastructure.Events;

/// <summary>
/// Publishes task-related <see cref="DomainEvent"/> instances to the Orleans task-event stream.
/// </summary>
public interface ITaskEventStreamPublisher
{
    /// <summary>
    /// Publishes the event to the per-user stream for async subscribers.
    /// </summary>
    /// <param name="domainEvent">Task lifecycle event.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Completion of the publish operation.</returns>
    Task PublishAsync(DomainEvent domainEvent, CancellationToken cancellationToken = default);
}
