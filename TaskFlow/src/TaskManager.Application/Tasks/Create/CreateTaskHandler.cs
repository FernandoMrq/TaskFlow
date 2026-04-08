using TaskManager.Application.Common;
using TaskManager.Application.DTOs;
using TaskManager.Application.Interfaces;
using TaskManager.Domain;
using DomainTask = TaskManager.Domain.Aggregates.Tasks.Task;

namespace TaskManager.Application.Tasks.Create;

/// <summary>
/// Orchestrates task creation across the relational store, domain-event dispatch, and Orleans grain projection.
/// </summary>
/// <remarks>
/// <para>Typical flow: create the aggregate (raising <see cref="TaskCreatedEvent"/>), persist to the relational
/// <c>tasks</c> table, dispatch domain events (composite SQL log + Orleans streams), then project into the grain via
/// <see cref="ITaskGrainSync.AfterTaskCommittedAsync"/>.</para>
/// <para>When the aggregate throws <see cref="DomainException"/>, the API maps that to <see cref="AppError.DomainRule"/> (HTTP 422).</para>
/// </remarks>
public sealed class CreateTaskHandler
{
    private readonly ITaskRepository _taskRepository;
    private readonly IDomainEventDispatcher _dispatcher;
    private readonly ITaskGrainSync _taskGrainSync;

    public CreateTaskHandler(
        ITaskRepository taskRepository,
        IDomainEventDispatcher dispatcher,
        ITaskGrainSync taskGrainSync)
    {
        _taskRepository = taskRepository;
        _dispatcher = dispatcher;
        _taskGrainSync = taskGrainSync;
    }

    public async Task<Result<TaskDto>> HandleAsync(CreateTaskCommand command, CancellationToken cancellationToken = default)
    {
        DomainTask task;
        try
        {
            // 1. Create aggregate: validates invariants and records TaskCreatedEvent on the entity.
            task = DomainTask.Create(
                command.UserId,
                command.Title,
                command.Description,
                command.DueDate,
                command.ClientTimezoneOffsetMinutes);
        }
        catch (DomainException ex)
        {
            return Result<TaskDto>.Fail(AppError.DomainRule(ex.Message));
        }

        // 2. Persist to the relational `tasks` table (queryable source of truth for lists/repository reads).
        await _taskRepository.SaveAsync(task, cancellationToken);

        // 3. Dispatch domain events (composite: SQL event log + Orleans streams) after the row exists.
        foreach (var evt in task.DomainEvents)
        {
            await _dispatcher.DispatchAsync(evt, cancellationToken);
        }

        // 4. Project into TaskGrain from persisted state (second leg of dual-write with grain storage).
        await _taskGrainSync.AfterTaskCommittedAsync(task.Id, cancellationToken);

        // 5. Clear in-memory domain events (already dispatched; avoids duplicate publish on reuse).
        task.ClearDomainEvents();

        return Result<TaskDto>.Ok(TaskDto.FromDomain(task));
    }
}
