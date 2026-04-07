using DomainTask = TaskManager.Domain.Aggregates.Tasks.Task;

namespace TaskManager.Application.DTOs;

public sealed class TaskDto
{
    public required Guid Id { get; init; }

    public required string Title { get; init; }

    public string? Description { get; init; }

    public required string Status { get; init; }

    public DateTime? DueDate { get; init; }

    public required Guid UserId { get; init; }

    public required bool IsOverdue { get; init; }

    public required DateTime CreatedAt { get; init; }

    public required DateTime UpdatedAt { get; init; }

    public static TaskDto FromDomain(DomainTask task)
    {
        return new TaskDto
        {
            Id = task.Id,
            Title = task.Title.Value,
            Description = task.Description.Value,
            Status = task.Status.Value,
            DueDate = task.DueDate?.Value,
            UserId = task.UserId,
            IsOverdue = task.IsOverdue,
            CreatedAt = task.CreatedAt,
            UpdatedAt = task.UpdatedAt
        };
    }
}
