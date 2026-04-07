using Orleans;
using DomainTask = TaskManager.Domain.Aggregates.Tasks.Task;

namespace TaskManager.Infrastructure.Grains;

[GenerateSerializer]
public sealed class TaskSnapshot
{
    [Id(0)] public Guid Id { get; set; }

    [Id(1)] public Guid UserId { get; set; }

    [Id(2)] public string Title { get; set; } = "";

    [Id(3)] public string? Description { get; set; }

    [Id(4)] public string Status { get; set; } = "";

    [Id(5)] public long? DueDateTicksUtc { get; set; }

    [Id(6)] public long CreatedAtTicksUtc { get; set; }

    [Id(7)] public long UpdatedAtTicksUtc { get; set; }

    [Id(8)] public bool IsDeleted { get; set; }

    public static TaskSnapshot FromDomain(DomainTask task, bool isDeleted = false)
    {
        long? dueTicks = null;
        if (task.DueDate is not null)
        {
            var dt = DateTime.SpecifyKind(task.DueDate.Value, DateTimeKind.Utc);
            dueTicks = dt.Ticks;
        }

        return new TaskSnapshot
        {
            Id = task.Id,
            UserId = task.UserId,
            Title = task.Title.Value,
            Description = task.Description.Value,
            Status = task.Status.Value,
            DueDateTicksUtc = dueTicks,
            CreatedAtTicksUtc = DateTime.SpecifyKind(task.CreatedAt, DateTimeKind.Utc).Ticks,
            UpdatedAtTicksUtc = DateTime.SpecifyKind(task.UpdatedAt, DateTimeKind.Utc).Ticks,
            IsDeleted = isDeleted
        };
    }

    public DomainTask ToDomain()
    {
        DateTime? dueDate = null;
        if (DueDateTicksUtc is long ticks)
        {
            dueDate = new DateTime(ticks, DateTimeKind.Utc);
        }

        return DomainTask.Reconstitute(
            Id,
            UserId,
            Title,
            Description,
            Status,
            dueDate,
            new DateTime(CreatedAtTicksUtc, DateTimeKind.Utc),
            new DateTime(UpdatedAtTicksUtc, DateTimeKind.Utc));
    }
}
