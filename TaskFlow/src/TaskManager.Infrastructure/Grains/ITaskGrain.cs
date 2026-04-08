using Orleans;

namespace TaskManager.Infrastructure.Grains;

/// <summary>
/// Orleans grain contract for one task's persisted snapshot (keyed by task id).
/// </summary>
public interface ITaskGrain : IGrainWithGuidKey
{
    /// <summary>Replaces grain state from a domain snapshot and persists it.</summary>
    Task InitializeAsync(TaskSnapshot snapshot, CancellationToken cancellationToken = default);

    /// <summary>Returns the current snapshot, or <c>null</c> if the task is soft-deleted in grain state.</summary>
    Task<TaskSnapshot?> GetAsync(CancellationToken cancellationToken = default);

    /// <summary>Updates persisted state from a full snapshot (after an edit in SQL).</summary>
    Task UpdateAsync(TaskSnapshot snapshot, CancellationToken cancellationToken = default);

    /// <summary>Mutates status and timestamp without a full snapshot round-trip.</summary>
    Task ChangeStatusAsync(string newStatus, CancellationToken cancellationToken = default);

    /// <summary>Marks grain state as deleted (tombstone) so <see cref="GetAsync"/> yields null.</summary>
    Task DeleteAsync(CancellationToken cancellationToken = default);
}
