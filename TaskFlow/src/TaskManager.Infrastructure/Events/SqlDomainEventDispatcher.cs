using System.Text.Json;
using TaskManager.Domain;
using TaskManager.Infrastructure.Persistence;

namespace TaskManager.Infrastructure.Events;

public sealed class SqlDomainEventDispatcher : IDomainEventDispatcher
{
    private readonly IDbConnectionFactory _connectionFactory;

    public SqlDomainEventDispatcher(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task DispatchAsync(DomainEvent domainEvent, CancellationToken cancellationToken = default)
    {
        var (taskId, userId, eventType) = Map(domainEvent);
        var payload = JsonSerializer.Serialize(domainEvent, domainEvent.GetType());
        var occurredAt = domainEvent.OccurredOn;

        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO task_event_log (task_id, user_id, event_type, payload, occurred_at)
            VALUES (@task_id, @user_id, @event_type, @payload, @occurred_at);
            """;
        command.Parameters.AddWithValue("@task_id", taskId);
        command.Parameters.AddWithValue("@user_id", userId);
        command.Parameters.AddWithValue("@event_type", eventType);
        command.Parameters.AddWithValue("@payload", payload);
        command.Parameters.AddWithValue("@occurred_at", occurredAt);
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    private static (Guid TaskId, Guid UserId, string EventType) Map(DomainEvent e) => e switch
    {
        UserCreatedEvent u => (Guid.Empty, u.UserId, nameof(UserCreatedEvent)),
        TaskCreatedEvent t => (t.TaskId, t.UserId, nameof(TaskCreatedEvent)),
        TaskUpdatedEvent t => (t.TaskId, t.UserId, nameof(TaskUpdatedEvent)),
        TaskStatusChangedEvent t => (t.TaskId, t.UserId, nameof(TaskStatusChangedEvent)),
        TaskDeletedEvent t => (t.TaskId, t.UserId, nameof(TaskDeletedEvent)),
        _ => (Guid.Empty, Guid.Empty, e.GetType().Name)
    };
}
