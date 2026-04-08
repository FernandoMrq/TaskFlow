namespace TaskManager.Domain;

/// <summary>
/// Base type for aggregate roots that collect domain events until the unit of work dispatches them.
/// </summary>
/// <remarks>
/// Events are raised in memory during command handling and cleared after successful persistence
/// so the same aggregate instance is not double-published on retry.
/// </remarks>
public abstract class AggregateRoot
{
    private readonly List<DomainEvent> _domainEvents = new();

    protected AggregateRoot()
    {
    }

    public IReadOnlyCollection<DomainEvent> DomainEvents => _domainEvents;

    protected void RaiseDomainEvent(DomainEvent domainEvent)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);
        _domainEvents.Add(domainEvent);
    }

    public void ClearDomainEvents() => _domainEvents.Clear();
}
