namespace TaskManager.Api.Contracts;

public sealed class CreateTaskRequest
{
    public required string Title { get; init; }

    public string? Description { get; init; }

    public DateTime? DueDate { get; init; }
}
