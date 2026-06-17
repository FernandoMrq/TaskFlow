using Microsoft.Extensions.Logging;
using Orleans;
using TaskManager.Application.Interfaces;
using TaskManager.Domain;

namespace TaskManager.Infrastructure.Grains;

/// <summary>
/// <see cref="TaskManager.Application.Interfaces.ITaskGrainSync"/> implementation: pushes committed SQL state into <see cref="ITaskGrain"/>.
/// </summary>
public sealed class TaskGrainSync : ITaskGrainSync
{
    private const int MaxAttempts = 3;

    private static readonly TimeSpan[] BackoffDelays =
    {
        TimeSpan.Zero,
        TimeSpan.FromMilliseconds(50),
        TimeSpan.FromMilliseconds(200),
    };

    private readonly IGrainFactory _grainFactory;
    private readonly ITaskRepository _tasks;
    private readonly ILogger<TaskGrainSync> _logger;

    public TaskGrainSync(
        IGrainFactory grainFactory,
        ITaskRepository tasks,
        ILogger<TaskGrainSync> logger)
    {
        _grainFactory = grainFactory;
        _tasks = tasks;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task AfterTaskCommittedAsync(Guid taskId, CancellationToken cancellationToken = default)
    {
        Exception? lastError = null;
        for (var attempt = 0; attempt < MaxAttempts; attempt++)
        {
            if (attempt > 0)
            {
                await Task.Delay(BackoffDelays[attempt], cancellationToken).ConfigureAwait(false);
                _logger.LogWarning(
                    lastError,
                    "Retrying Orleans grain projection for task {TaskId} (attempt {Attempt} of {MaxAttempts}).",
                    taskId,
                    attempt + 1,
                    MaxAttempts);
            }

            try
            {
                await ProjectOnceAsync(taskId, cancellationToken).ConfigureAwait(false);
                return;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                lastError = ex;
            }
        }

        _logger.LogError(
            lastError,
            "Orleans grain projection failed after {MaxAttempts} attempts for task {TaskId}. SQL remains committed; reconcile grain state operationally.",
            MaxAttempts,
            taskId);

        throw lastError!;
    }

    private async Task ProjectOnceAsync(Guid taskId, CancellationToken cancellationToken)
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
