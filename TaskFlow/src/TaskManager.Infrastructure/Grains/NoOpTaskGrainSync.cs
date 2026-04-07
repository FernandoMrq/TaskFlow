using TaskManager.Application.Interfaces;

namespace TaskManager.Infrastructure.Grains;

public sealed class NoOpTaskGrainSync : ITaskGrainSync
{
    public Task AfterTaskCommittedAsync(Guid taskId, CancellationToken cancellationToken = default) =>
        Task.CompletedTask;
}
