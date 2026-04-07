using TaskManager.Application.Common;
using TaskManager.Application.DTOs;
using TaskManager.Application.Interfaces;
using TaskManager.Domain;
using DomainTaskStatus = TaskManager.Domain.ValueObjects.TaskStatus;

namespace TaskManager.Application.Tasks.ChangeStatus;

public sealed class ChangeTaskStatusHandler
{
    private readonly ITaskRepository _taskRepository;
    private readonly IDomainEventDispatcher _dispatcher;
    private readonly ITaskGrainSync _taskGrainSync;

    public ChangeTaskStatusHandler(
        ITaskRepository taskRepository,
        IDomainEventDispatcher dispatcher,
        ITaskGrainSync taskGrainSync)
    {
        _taskRepository = taskRepository;
        _dispatcher = dispatcher;
        _taskGrainSync = taskGrainSync;
    }

    public async Task<Result<TaskDto>> HandleAsync(
        ChangeTaskStatusCommand command,
        CancellationToken cancellationToken = default)
    {
        var task = await _taskRepository.GetByIdAsync(command.TaskId, cancellationToken);
        if (task is null)
        {
            return Result<TaskDto>.Fail(AppError.NotFound());
        }

        if (task.UserId != command.UserId)
        {
            return Result<TaskDto>.Fail(AppError.NotFound());
        }

        DomainTaskStatus newStatus;
        try
        {
            newStatus = DomainTaskStatus.From(command.NewStatus);
        }
        catch (DomainException ex)
        {
            return Result<TaskDto>.Fail(AppError.DomainRule(ex.Message));
        }

        try
        {
            task.ChangeStatus(newStatus);
        }
        catch (InvalidStatusTransitionException ex)
        {
            return Result<TaskDto>.Fail(AppError.DomainRule(ex.Message));
        }

        await _taskRepository.UpdateAsync(task, cancellationToken);

        // Dual-write ordering: domain first, persistence, then domain events and grain/stream hooks.
        foreach (var evt in task.DomainEvents)
        {
            await _dispatcher.DispatchAsync(evt, cancellationToken);
        }

        await _taskGrainSync.AfterTaskCommittedAsync(task.Id, cancellationToken);

        task.ClearDomainEvents();

        return Result<TaskDto>.Ok(TaskDto.FromDomain(task));
    }
}
