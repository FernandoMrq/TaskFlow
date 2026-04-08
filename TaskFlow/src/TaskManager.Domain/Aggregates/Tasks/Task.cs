using TaskManager.Domain;
using TaskManager.Domain.ValueObjects;
using DomainTaskStatus = TaskManager.Domain.ValueObjects.TaskStatus;

namespace TaskManager.Domain.Aggregates.Tasks;

public sealed class Task : AggregateRoot
{
    public Guid Id { get; private set; }
    public TaskTitle Title { get; private set; } = null!;
    public TaskDescription Description { get; private set; } = null!;
    public DomainTaskStatus Status { get; private set; } = null!;
    public DueDate? DueDate { get; private set; }
    public Guid UserId { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    private Task()
    {
    }

    public static Task Create(Guid userId, string title, string? description, DateTime? dueDate, int? clientTimezoneOffsetMinutes = null)
    {
        var task = new Task
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Title = TaskTitle.Create(title),
            Description = TaskDescription.Create(description),
            Status = DomainTaskStatus.Todo,
            DueDate = DueDate.CreateForNew(dueDate, clientTimezoneOffsetMinutes),
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        task.RaiseDomainEvent(new TaskCreatedEvent(task.Id, task.UserId, task.Title.Value, DateTimeOffset.UtcNow));
        return task;
    }

    public static Task Reconstitute(
        Guid id,
        Guid userId,
        string title,
        string? description,
        string status,
        DateTime? dueDate,
        DateTime createdAt,
        DateTime updatedAt)
    {
        return new Task
        {
            Id = id,
            UserId = userId,
            Title = TaskTitle.Create(title),
            Description = TaskDescription.Create(description),
            Status = DomainTaskStatus.From(status),
            DueDate = DueDate.Reconstitute(dueDate),
            CreatedAt = createdAt,
            UpdatedAt = updatedAt
        };
    }

    public void ChangeStatus(DomainTaskStatus newStatus)
    {
        if (!Status.CanTransitionTo(newStatus))
        {
            throw new InvalidStatusTransitionException(Status, newStatus);
        }

        var previous = Status;
        Status = newStatus;
        UpdatedAt = DateTime.UtcNow;

        RaiseDomainEvent(new TaskStatusChangedEvent(
            Id,
            UserId,
            previous.Value,
            newStatus.Value,
            DateTimeOffset.UtcNow));
    }

    public void Update(string title, string? description, DateTime? dueDate, int? clientTimezoneOffsetMinutes = null)
    {
        if (Status == DomainTaskStatus.Done)
        {
            throw new DomainException("Completed tasks are immutable.");
        }

        Title = TaskTitle.Create(title);
        Description = TaskDescription.Create(description);
        DueDate = DueDate.CreateForNew(dueDate, clientTimezoneOffsetMinutes);
        UpdatedAt = DateTime.UtcNow;

        RaiseDomainEvent(new TaskUpdatedEvent(Id, UserId, DateTimeOffset.UtcNow));
    }

    public void Delete()
    {
        if (Status == DomainTaskStatus.Done)
        {
            throw new DomainException("Completed tasks cannot be deleted.");
        }

        RaiseDomainEvent(new TaskDeletedEvent(Id, UserId, DateTimeOffset.UtcNow));
    }

    public bool IsOverdue =>
        DueDate is not null
        && DueDate.IsOverdue
        && Status != DomainTaskStatus.Done;
}
