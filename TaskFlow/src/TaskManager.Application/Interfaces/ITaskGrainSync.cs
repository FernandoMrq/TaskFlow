namespace TaskManager.Application.Interfaces;

/// <summary>
/// Application-level hook for Orleans grains / streams (implemented in P-07). Keeps Application free of Orleans types.
/// </summary>
public interface ITaskGrainSync
{
    Task AfterTaskCommittedAsync(Guid taskId, CancellationToken cancellationToken = default);
}
