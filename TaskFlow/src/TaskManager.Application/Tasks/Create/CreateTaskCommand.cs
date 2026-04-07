namespace TaskManager.Application.Tasks.Create;

public sealed class CreateTaskCommand
{
    public required Guid UserId { get; init; }

    public required string Title { get; init; }

    public string? Description { get; init; }

    public DateTime? DueDate { get; init; }
}
