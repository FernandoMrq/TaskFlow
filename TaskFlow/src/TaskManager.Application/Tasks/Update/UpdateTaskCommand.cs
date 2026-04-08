namespace TaskManager.Application.Tasks.Update;

public sealed class UpdateTaskCommand
{
    public required Guid TaskId { get; init; }

    public required Guid UserId { get; init; }

    public required string Title { get; init; }

    public string? Description { get; init; }

    public DateTime? DueDate { get; init; }

    /// <summary>Optional: JavaScript <c>Date.getTimezoneOffset()</c> for calendar "today" when validating due dates.</summary>
    public int? ClientTimezoneOffsetMinutes { get; init; }
}
