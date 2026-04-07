using Orleans;

namespace TaskManager.Infrastructure.Grains;

public interface ITaskGrain : IGrainWithGuidKey
{
    Task InitializeAsync(TaskSnapshot snapshot, CancellationToken cancellationToken = default);

    Task<TaskSnapshot?> GetAsync(CancellationToken cancellationToken = default);

    Task UpdateAsync(TaskSnapshot snapshot, CancellationToken cancellationToken = default);

    Task ChangeStatusAsync(string newStatus, CancellationToken cancellationToken = default);

    Task DeleteAsync(CancellationToken cancellationToken = default);
}
