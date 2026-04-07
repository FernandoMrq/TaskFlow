namespace TaskManager.Application.Tasks.ChangeStatus;

public sealed class ChangeTaskStatusCommand
{
    public required Guid TaskId { get; init; }

    public required Guid UserId { get; init; }

    public required string NewStatus { get; init; }
}
