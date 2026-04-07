using System.Text.Json;
using TaskManager.Domain;
using TaskManager.Infrastructure.Persistence;

namespace TaskManager.Infrastructure.Events;

/// <summary>
/// Persists registration events to SQL. Task lifecycle events are written via Orleans stream → <see cref="TaskEventHandlerGrain"/> → <see cref="IEventLogRepository"/>.
/// </summary>
public sealed class SqlDomainEventDispatcher
{
    private readonly IDbConnectionFactory _connectionFactory;

    public SqlDomainEventDispatcher(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task DispatchAsync(UserCreatedEvent domainEvent, CancellationToken cancellationToken = default)
    {
        var payload = JsonSerializer.Serialize(domainEvent, domainEvent.GetType());
        var occurredAt = domainEvent.OccurredOn;

        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO task_event_log (task_id, user_id, event_type, payload, occurred_at)
            VALUES (@task_id, @user_id, @event_type, @payload, @occurred_at);
            """;
        command.Parameters.AddWithValue("@task_id", Guid.Empty);
        command.Parameters.AddWithValue("@user_id", domainEvent.UserId);
        command.Parameters.AddWithValue("@event_type", nameof(UserCreatedEvent));
        command.Parameters.AddWithValue("@payload", payload);
        command.Parameters.AddWithValue("@occurred_at", occurredAt);
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }
}
