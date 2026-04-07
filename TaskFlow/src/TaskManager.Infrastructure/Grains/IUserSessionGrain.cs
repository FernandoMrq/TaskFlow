using Orleans;

namespace TaskManager.Infrastructure.Grains;

public interface IUserSessionGrain : IGrainWithStringKey
{
    Task AddTaskAsync(Guid taskId, CancellationToken cancellationToken = default);

    Task RemoveTaskAsync(Guid taskId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Guid>> GetTaskIdsAsync(CancellationToken cancellationToken = default);
}
