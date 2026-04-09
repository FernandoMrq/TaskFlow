using System.Text.Json;
using TaskManager.Domain;

namespace TaskManager.Infrastructure.Events;

/// <summary>
/// Persists registration events to SQL via <see cref="IEventLogRepository"/> (no task id). Task lifecycle events use the same log with a non-null task id.
/// </summary>
public sealed class SqlDomainEventDispatcher
{
    private readonly IEventLogRepository _eventLog;

    public SqlDomainEventDispatcher(IEventLogRepository eventLog)
    {
        _eventLog = eventLog;
    }

    public async Task DispatchAsync(UserCreatedEvent domainEvent, CancellationToken cancellationToken = default)
    {
        var payload = JsonSerializer.Serialize(domainEvent, domainEvent.GetType());
        var entry = new TaskEventLogEntry(
            null,
            domainEvent.UserId,
            nameof(UserCreatedEvent),
            payload,
            domainEvent.OccurredOn);
        await _eventLog.AppendAsync(entry, cancellationToken).ConfigureAwait(false);
    }
}
