namespace TaskManager.Api.Contracts;

public sealed class ChangeTaskStatusRequest
{
    public required string NewStatus { get; init; }
}
