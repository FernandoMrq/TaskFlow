namespace TaskManager.Application.Interfaces;

/// <summary>
/// After SQL transaction commits, synchronizes Orleans grain state from the relational task row (or removes the grain if deleted).
/// </summary>
/// <remarks>
/// Keeps the Application layer free of Orleans types; implemented in Infrastructure.
/// </remarks>
public interface ITaskGrainSync
{
    /// <summary>
    /// Reloads the task from <see cref="TaskManager.Domain.ITaskRepository"/> and initializes or deletes the grain for <paramref name="taskId"/>.
    /// </summary>
    Task AfterTaskCommittedAsync(Guid taskId, CancellationToken cancellationToken = default);
}
