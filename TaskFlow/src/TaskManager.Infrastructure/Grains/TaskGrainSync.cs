using Orleans;
using TaskManager.Application.Interfaces;
using TaskManager.Domain;

namespace TaskManager.Infrastructure.Grains;

/// <summary>
/// <see cref="TaskManager.Application.Interfaces.ITaskGrainSync"/> implementation: pushes committed SQL state into <see cref="ITaskGrain"/>.
/// </summary>
public sealed class TaskGrainSync : ITaskGrainSync
{
    private readonly IGrainFactory _grainFactory;
    private readonly ITaskRepository _tasks;

    public TaskGrainSync(IGrainFactory grainFactory, ITaskRepository tasks)
    {
        _grainFactory = grainFactory;
        _tasks = tasks;
    }

    public async Task AfterTaskCommittedAsync(Guid taskId, CancellationToken cancellationToken = default)
    {
        var task = await _tasks.GetByIdAsync(taskId, cancellationToken).ConfigureAwait(false);
        var grain = _grainFactory.GetGrain<ITaskGrain>(taskId);
        if (task is null)
        {
            await grain.DeleteAsync(cancellationToken).ConfigureAwait(false);
            return;
        }

        await grain.InitializeAsync(TaskSnapshot.FromDomain(task), cancellationToken).ConfigureAwait(false);
    }
}
