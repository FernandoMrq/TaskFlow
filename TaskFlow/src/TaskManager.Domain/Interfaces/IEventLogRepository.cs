namespace TaskManager.Domain;

/// <summary>
/// Append-only store for domain events (audit and troubleshooting alongside Orleans streams).
/// </summary>
public interface IEventLogRepository
{
    Task AppendAsync(TaskEventLogEntry entry, CancellationToken cancellationToken = default);
}
