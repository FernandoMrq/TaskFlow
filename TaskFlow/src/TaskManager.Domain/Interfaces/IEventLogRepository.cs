namespace TaskManager.Domain;

public interface IEventLogRepository
{
    Task AppendAsync(TaskEventLogEntry entry, CancellationToken cancellationToken = default);
}
