using TaskManager.Domain;

namespace TaskManager.Infrastructure.Events;

public sealed class CompositeDomainEventDispatcher : IDomainEventDispatcher
{
    private readonly SqlDomainEventDispatcher _sql;
    private readonly OrleansStreamDomainEventDispatcher _streams;

    public CompositeDomainEventDispatcher(
        SqlDomainEventDispatcher sql,
        OrleansStreamDomainEventDispatcher streams)
    {
        _sql = sql;
        _streams = streams;
    }

    public async Task DispatchAsync(DomainEvent domainEvent, CancellationToken cancellationToken = default)
    {
        switch (domainEvent)
        {
            case UserCreatedEvent u:
                await _sql.DispatchAsync(u, cancellationToken).ConfigureAwait(false);
                return;
            case TaskCreatedEvent or TaskUpdatedEvent or TaskStatusChangedEvent or TaskDeletedEvent:
                await _streams.PublishAsync(domainEvent, cancellationToken).ConfigureAwait(false);
                return;
            default:
                throw new InvalidOperationException($"Unhandled domain event: {domainEvent.GetType().Name}");
        }
    }
}
