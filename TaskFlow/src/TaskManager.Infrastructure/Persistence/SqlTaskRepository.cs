using Microsoft.Data.SqlClient;
using TaskManager.Domain;
using DomainTask = TaskManager.Domain.Aggregates.Tasks.Task;
using DomainTaskStatus = TaskManager.Domain.ValueObjects.TaskStatus;

namespace TaskManager.Infrastructure.Persistence;

/// <summary>
/// <see cref="ITaskRepository"/> backed by parameterized SQL (explicit columns, soft-delete filter, allowlisted sort mapping).
/// </summary>
public sealed class SqlTaskRepository : ITaskRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public SqlTaskRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task SaveAsync(DomainTask task, CancellationToken cancellationToken = default)
    {
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO tasks (id, title, description, status, due_date, user_id, is_deleted, created_at, updated_at)
            VALUES (@id, @title, @description, @status, @due_date, @user_id, 0, @created_at, @updated_at);
            """;
        AddTaskParameters(command, task);
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task<DomainTask?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT id, user_id, title, description, status, due_date, created_at, updated_at
            FROM tasks
            WHERE id = @id AND is_deleted = 0;
            """;
        command.Parameters.AddWithValue("@id", id);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            return null;
        }

        return Map(reader);
    }

    public async Task<IReadOnlyList<DomainTask>> GetByUserIdPagedAsync(
        Guid userId,
        DomainTaskStatus? status,
        int page,
        int pageSize,
        TaskListSort sort,
        CancellationToken cancellationToken = default)
    {
        var offset = Math.Max(0, (page - 1) * pageSize);
        var (orderColumn, desc) = sort.Field switch
        {
            TaskSortField.CreatedAt => ("created_at", sort.Descending),
            TaskSortField.UpdatedAt => ("updated_at", sort.Descending),
            TaskSortField.DueDate => ("due_date", sort.Descending),
            TaskSortField.Title => ("title", sort.Descending),
            TaskSortField.Status => ("status", sort.Descending),
            _ => throw new ArgumentOutOfRangeException(nameof(sort), sort.Field, null)
        };
        var orderDir = desc ? "DESC" : "ASC";

        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = $"""
            SELECT id, user_id, title, description, status, due_date, created_at, updated_at
            FROM tasks
            WHERE user_id = @user_id AND is_deleted = 0
              AND (@status IS NULL OR status = @status)
            ORDER BY {orderColumn} {orderDir}
            OFFSET @offset ROWS FETCH NEXT @page_size ROWS ONLY;
            """;
        command.Parameters.AddWithValue("@user_id", userId);
        command.Parameters.AddWithValue("@status", status is null ? DBNull.Value : status.Value);
        command.Parameters.AddWithValue("@offset", offset);
        command.Parameters.AddWithValue("@page_size", pageSize);

        var list = new List<DomainTask>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            list.Add(Map(reader));
        }

        return list;
    }

    public async Task<int> CountByUserIdAsync(
        Guid userId,
        DomainTaskStatus? status,
        CancellationToken cancellationToken = default)
    {
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT COUNT(1)
            FROM tasks
            WHERE user_id = @user_id AND is_deleted = 0
              AND (@status IS NULL OR status = @status);
            """;
        command.Parameters.AddWithValue("@user_id", userId);
        command.Parameters.AddWithValue("@status", status is null ? DBNull.Value : status.Value);
        var scalar = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        return Convert.ToInt32(scalar);
    }

    public async Task UpdateAsync(DomainTask task, CancellationToken cancellationToken = default)
    {
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE tasks
            SET title = @title,
                description = @description,
                status = @status,
                due_date = @due_date,
                updated_at = @updated_at
            WHERE id = @id AND is_deleted = 0;
            """;
        AddTaskParameters(command, task);
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE tasks SET is_deleted = 1, updated_at = SYSDATETIMEOFFSET() WHERE id = @id AND is_deleted = 0;
            """;
        command.Parameters.AddWithValue("@id", id);
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    private static void AddTaskParameters(SqlCommand command, DomainTask task)
    {
        command.Parameters.AddWithValue("@id", task.Id);
        command.Parameters.AddWithValue("@title", task.Title.Value);
        command.Parameters.AddWithValue("@description", (object?)task.Description.Value ?? DBNull.Value);
        command.Parameters.AddWithValue("@status", task.Status.Value);
        if (task.DueDate is null)
        {
            command.Parameters.AddWithValue("@due_date", DBNull.Value);
        }
        else
        {
            var dto = DateTime.SpecifyKind(task.DueDate.Value, DateTimeKind.Utc);
            command.Parameters.AddWithValue("@due_date", new DateTimeOffset(dto));
        }

        command.Parameters.AddWithValue("@user_id", task.UserId);
        var created = DateTime.SpecifyKind(task.CreatedAt, DateTimeKind.Utc);
        var updated = DateTime.SpecifyKind(task.UpdatedAt, DateTimeKind.Utc);
        command.Parameters.AddWithValue("@created_at", new DateTimeOffset(created));
        command.Parameters.AddWithValue("@updated_at", new DateTimeOffset(updated));
    }

    private static DomainTask Map(SqlDataReader reader)
    {
        var id = reader.GetGuid(0);
        var userId = reader.GetGuid(1);
        var title = reader.GetString(2);
        var description = reader.IsDBNull(3) ? null : reader.GetString(3);
        var status = reader.GetString(4);
        DateTime? dueDate = null;
        if (!reader.IsDBNull(5))
        {
            dueDate = reader.GetFieldType(5) == typeof(DateTimeOffset)
                ? reader.GetDateTimeOffset(5).UtcDateTime
                : DateTime.SpecifyKind(reader.GetDateTime(5), DateTimeKind.Utc);
        }

        var createdAt = reader.GetFieldType(6) == typeof(DateTimeOffset)
            ? reader.GetDateTimeOffset(6).UtcDateTime
            : DateTime.SpecifyKind(reader.GetDateTime(6), DateTimeKind.Utc);
        var updatedAt = reader.GetFieldType(7) == typeof(DateTimeOffset)
            ? reader.GetDateTimeOffset(7).UtcDateTime
            : DateTime.SpecifyKind(reader.GetDateTime(7), DateTimeKind.Utc);

        return DomainTask.Reconstitute(id, userId, title, description, status, dueDate, createdAt, updatedAt);
    }
}
