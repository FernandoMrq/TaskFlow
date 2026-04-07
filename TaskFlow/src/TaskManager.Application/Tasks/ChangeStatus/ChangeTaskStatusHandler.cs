using TaskManager.Application.Common;
using TaskManager.Application.DTOs;
using TaskManager.Domain;
using DomainTaskStatus = TaskManager.Domain.ValueObjects.TaskStatus;

namespace TaskManager.Application.Tasks.ChangeStatus;

public sealed class ChangeTaskStatusHandler
{
    private readonly ITaskRepository _taskRepository;
    private readonly IDomainEventDispatcher _dispatcher;

    public ChangeTaskStatusHandler(ITaskRepository taskRepository, IDomainEventDispatcher dispatcher)
    {
        _taskRepository = taskRepository;
        _dispatcher = dispatcher;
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

        foreach (var evt in task.DomainEvents)
        {
            await _dispatcher.DispatchAsync(evt, cancellationToken);
        }

        task.ClearDomainEvents();

        return Result<TaskDto>.Ok(TaskDto.FromDomain(task));
    }
}
