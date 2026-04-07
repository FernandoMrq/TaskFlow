using Orleans;
using Orleans.Runtime;

namespace TaskManager.Infrastructure.Grains;

public sealed class UserSessionGrain : Grain, IUserSessionGrain
{
    private readonly IPersistentState<UserSessionGrainState> _state;

    public UserSessionGrain([PersistentState("session", "Default")] IPersistentState<UserSessionGrainState> state)
    {
        _state = state;
    }

    public async Task AddTaskAsync(Guid taskId, CancellationToken cancellationToken = default)
    {
        if (!_state.State.TaskIds.Contains(taskId))
        {
            _state.State.TaskIds.Add(taskId);
            await _state.WriteStateAsync().ConfigureAwait(false);
        }
    }

    public async Task RemoveTaskAsync(Guid taskId, CancellationToken cancellationToken = default)
    {
        if (_state.State.TaskIds.Remove(taskId))
        {
            await _state.WriteStateAsync().ConfigureAwait(false);
        }
    }

    public Task<IReadOnlyList<Guid>> GetTaskIdsAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Guid>>(_state.State.TaskIds.ToArray());
}
