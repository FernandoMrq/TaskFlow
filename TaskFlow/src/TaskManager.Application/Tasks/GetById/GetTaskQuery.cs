namespace TaskManager.Application.Tasks.GetById;

public sealed class GetTaskQuery
{
    public required Guid TaskId { get; init; }

    public required Guid UserId { get; init; }
}
