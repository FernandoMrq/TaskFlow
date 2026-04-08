using TaskManager.Application.Common;
using TaskManager.Application.DTOs;
using TaskManager.Application.Interfaces;
using TaskManager.Domain;

namespace TaskManager.Application.Tasks.Update;

public sealed class UpdateTaskHandler
{
    private readonly ITaskRepository _taskRepository;
    private readonly IDomainEventDispatcher _dispatcher;
    private readonly ITaskGrainSync _taskGrainSync;

    public UpdateTaskHandler(
        ITaskRepository taskRepository,
        IDomainEventDispatcher dispatcher,
        ITaskGrainSync taskGrainSync)
    {
        _taskRepository = taskRepository;
        _dispatcher = dispatcher;
        _taskGrainSync = taskGrainSync;
    }

    public async Task<Result<TaskDto>> HandleAsync(UpdateTaskCommand command, CancellationToken cancellationToken = default)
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

        try
        {
            task.Update(command.Title, command.Description, command.DueDate, command.ClientTimezoneOffsetMinutes);
        }
        catch (DomainException ex)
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
