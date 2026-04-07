using DomainTask = TaskManager.Domain.Aggregates.Tasks.Task;
using DomainTaskStatus = TaskManager.Domain.ValueObjects.TaskStatus;

namespace TaskManager.Domain;

public interface ITaskRepository
{
    Task SaveAsync(DomainTask task, CancellationToken cancellationToken = default);

    Task<DomainTask?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<DomainTask>> GetByUserIdPagedAsync(
        Guid userId,
        DomainTaskStatus? status,
        int page,
        int pageSize,
        TaskListSort sort,
        CancellationToken cancellationToken = default);

    Task<int> CountByUserIdAsync(Guid userId, DomainTaskStatus? status, CancellationToken cancellationToken = default);

    Task UpdateAsync(DomainTask task, CancellationToken cancellationToken = default);

    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
