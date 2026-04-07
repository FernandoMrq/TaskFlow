using DomainTask = TaskManager.Domain.Aggregates.Tasks.Task;

namespace TaskManager.Application.DTOs;

public sealed class TaskSummaryDto
{
    public required Guid Id { get; init; }

    public required string Title { get; init; }

    public required string Status { get; init; }

    public DateTime? DueDate { get; init; }

    public required bool IsOverdue { get; init; }

    public static TaskSummaryDto FromDomain(DomainTask task)
    {
        return new TaskSummaryDto
        {
            Id = task.Id,
            Title = task.Title.Value,
            Status = task.Status.Value,
            DueDate = task.DueDate?.Value,
            IsOverdue = task.IsOverdue
        };
    }
}
