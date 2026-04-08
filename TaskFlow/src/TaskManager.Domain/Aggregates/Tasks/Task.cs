using TaskManager.Domain;
using TaskManager.Domain.ValueObjects;
using DomainTaskStatus = TaskManager.Domain.ValueObjects.TaskStatus;

namespace TaskManager.Domain.Aggregates.Tasks;

/// <summary>
/// Aggregate root for a user-owned task: title, description, due date, and status transitions.
/// </summary>
/// <remarks>
/// <para>Rich domain model for the task lifecycle.</para>
/// <list type="bullet">
/// <item><description>Factory and reconstitution only (private constructor): creation and load paths are explicit.</description></item>
/// <item><description>Status transitions use <see cref="TaskStatus"/> (state machine); Done is terminal for updates and deletes.</description></item>
/// <item><description>Domain events are raised on create, update, status change, and delete; handlers dispatch after persistence.</description></item>
/// <item><description>No dependencies on Orleans, EF, or infrastructure types.</description></item>
/// </list>
/// </remarks>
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

    /// <summary>
    /// Creates a new task for the given user, validates inputs, and raises <see cref="TaskCreatedEvent"/>.
    /// </summary>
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

    /// <summary>
    /// Rebuilds a task from persisted fields (repository / grain snapshot). No domain validation beyond value-object parsing.
    /// </summary>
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

    /// <summary>
    /// Moves the task to <paramref name="newStatus"/> if the transition is allowed by the state machine.
    /// </summary>
    /// <exception cref="InvalidStatusTransitionException">When the transition is invalid (e.g. from Done).</exception>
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

    /// <summary>
    /// Updates mutable fields. Not allowed when status is <see cref="TaskStatus.Done"/>.
    /// </summary>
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

    /// <summary>
    /// Raises <see cref="TaskDeletedEvent"/>. Not allowed when status is <see cref="TaskStatus.Done"/>.
    /// </summary>
    public void Delete()
    {
        if (Status == DomainTaskStatus.Done)
        {
            throw new DomainException("Completed tasks cannot be deleted.");
        }

        RaiseDomainEvent(new TaskDeletedEvent(Id, UserId, DateTimeOffset.UtcNow));
    }

    /// <summary>True when the task has a due date in the past and is not completed.</summary>
    public bool IsOverdue =>
        DueDate is not null
        && DueDate.IsOverdue
        && Status != DomainTaskStatus.Done;
}
