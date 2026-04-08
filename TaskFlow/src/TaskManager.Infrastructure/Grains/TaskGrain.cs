using Orleans;
using Orleans.Runtime;

namespace TaskManager.Infrastructure.Grains;

/// <summary>
/// Orleans projection for a single task: persistent grain state for fast activation and single-writer concurrency per task key.
/// </summary>
/// <remarks>
/// <para>Grain state (ADO.NET storage) supports low-latency reads and writes keyed by task id.
/// The relational <c>tasks</c> table supports queryable lists and foreign keys to users; the application layer writes both
/// (see <see cref="TaskManager.Application.Tasks.Create.CreateTaskHandler"/> and <see cref="TaskGrainSync"/>).</para>
/// <para>In production, dual-write is often replaced by event sourcing or CQRS projections.</para>
/// </remarks>
public sealed class TaskGrain : Grain, ITaskGrain
{
    private readonly IPersistentState<TaskGrainState> _state;

    public TaskGrain([PersistentState("task", "Default")] IPersistentState<TaskGrainState> state)
    {
        _state = state;
    }

    public async Task InitializeAsync(TaskSnapshot snapshot, CancellationToken cancellationToken = default)
    {
        ApplySnapshot(snapshot);
        await _state.WriteStateAsync().ConfigureAwait(false);
    }

    public Task<TaskSnapshot?> GetAsync(CancellationToken cancellationToken = default)
    {
        if (_state.State.IsDeleted)
        {
            return Task.FromResult<TaskSnapshot?>(null);
        }

        return Task.FromResult<TaskSnapshot?>(ToSnapshot(_state.State));
    }

    public async Task UpdateAsync(TaskSnapshot snapshot, CancellationToken cancellationToken = default)
    {
        EnsureNotDeleted();
        ApplySnapshot(snapshot);
        await _state.WriteStateAsync().ConfigureAwait(false);
    }

    public async Task ChangeStatusAsync(string newStatus, CancellationToken cancellationToken = default)
    {
        EnsureNotDeleted();
        _state.State.Status = newStatus;
        _state.State.UpdatedAtTicksUtc = DateTime.UtcNow.Ticks;
        await _state.WriteStateAsync().ConfigureAwait(false);
    }

    public async Task DeleteAsync(CancellationToken cancellationToken = default)
    {
        if (_state.State.Id == Guid.Empty)
        {
            _state.State.Id = this.GetPrimaryKey();
        }

        if (_state.State.IsDeleted)
        {
            return;
        }

        _state.State.IsDeleted = true;
        _state.State.UpdatedAtTicksUtc = DateTime.UtcNow.Ticks;
        await _state.WriteStateAsync().ConfigureAwait(false);
    }

    private void EnsureNotDeleted()
    {
        if (_state.State.IsDeleted)
        {
            throw new InvalidOperationException("The task is deleted.");
        }
    }

    private void ApplySnapshot(TaskSnapshot snapshot)
    {
        _state.State.Id = snapshot.Id;
        _state.State.UserId = snapshot.UserId;
        _state.State.Title = snapshot.Title;
        _state.State.Description = snapshot.Description;
        _state.State.Status = snapshot.Status;
        _state.State.DueDateTicksUtc = snapshot.DueDateTicksUtc;
        _state.State.CreatedAtTicksUtc = snapshot.CreatedAtTicksUtc;
        _state.State.UpdatedAtTicksUtc = snapshot.UpdatedAtTicksUtc;
        _state.State.IsDeleted = snapshot.IsDeleted;
    }

    private static TaskSnapshot ToSnapshot(TaskGrainState s)
    {
        return new TaskSnapshot
        {
            Id = s.Id,
            UserId = s.UserId,
            Title = s.Title,
            Description = s.Description,
            Status = s.Status,
            DueDateTicksUtc = s.DueDateTicksUtc,
            CreatedAtTicksUtc = s.CreatedAtTicksUtc,
            UpdatedAtTicksUtc = s.UpdatedAtTicksUtc,
            IsDeleted = s.IsDeleted
        };
    }
}
