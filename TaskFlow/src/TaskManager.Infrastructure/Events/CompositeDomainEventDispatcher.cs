using System.Text.Json;
using TaskManager.Domain;

namespace TaskManager.Infrastructure.Events;

public sealed class CompositeDomainEventDispatcher : IDomainEventDispatcher
{
    private readonly SqlDomainEventDispatcher _sql;
    private readonly ITaskEventStreamPublisher _streams;
    private readonly IEventLogRepository _eventLog;

    public CompositeDomainEventDispatcher(
        SqlDomainEventDispatcher sql,
        ITaskEventStreamPublisher streams,
        IEventLogRepository eventLog)
    {
        _sql = sql;
        _streams = streams;
        _eventLog = eventLog;
    }

    public async Task DispatchAsync(DomainEvent domainEvent, CancellationToken cancellationToken = default)
    {
        switch (domainEvent)
        {
            case UserCreatedEvent u:
                await _sql.DispatchAsync(u, cancellationToken).ConfigureAwait(false);
                return;
            case TaskCreatedEvent or TaskUpdatedEvent or TaskStatusChangedEvent or TaskDeletedEvent:
                var entry = CreateTaskEventLogEntry(domainEvent);
                await _eventLog.AppendAsync(entry, cancellationToken).ConfigureAwait(false);
                await _streams.PublishAsync(domainEvent, cancellationToken).ConfigureAwait(false);
                return;
            default:
                throw new InvalidOperationException($"Unhandled domain event: {domainEvent.GetType().Name}");
        }
    }

    private static TaskEventLogEntry CreateTaskEventLogEntry(DomainEvent domainEvent)
    {
        var payload = JsonSerializer.Serialize(domainEvent, domainEvent.GetType());
        var (taskId, userId) = GetTaskAndUser(domainEvent);
        return new TaskEventLogEntry(taskId, userId, domainEvent.GetType().Name, payload, domainEvent.OccurredOn);
    }

    private static (Guid TaskId, Guid UserId) GetTaskAndUser(DomainEvent e) => e switch
    {
        TaskCreatedEvent t => (t.TaskId, t.UserId),
        TaskUpdatedEvent t => (t.TaskId, t.UserId),
        TaskStatusChangedEvent t => (t.TaskId, t.UserId),
        TaskDeletedEvent t => (t.TaskId, t.UserId),
        _ => throw new InvalidOperationException($"Not a task lifecycle event: {e.GetType().Name}")
    };
}
