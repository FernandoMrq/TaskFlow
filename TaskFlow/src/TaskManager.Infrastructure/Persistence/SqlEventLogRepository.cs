using TaskManager.Domain;

namespace TaskManager.Infrastructure.Persistence;

/// <summary>
/// Appends domain events to <c>task_event_log</c> as JSON payloads (dual-write with stream dispatch).
/// </summary>
public sealed class SqlEventLogRepository : IEventLogRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public SqlEventLogRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task AppendAsync(TaskEventLogEntry entry, CancellationToken cancellationToken = default)
    {
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO task_event_log (task_id, user_id, event_type, payload, occurred_at)
            VALUES (@task_id, @user_id, @event_type, @payload, @occurred_at);
            """;
        command.Parameters.AddWithValue("@task_id", entry.TaskId);
        command.Parameters.AddWithValue("@user_id", entry.UserId);
        command.Parameters.AddWithValue("@event_type", entry.EventType);
        command.Parameters.AddWithValue("@payload", entry.PayloadJson);
        command.Parameters.AddWithValue("@occurred_at", entry.OccurredAt);
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }
}
