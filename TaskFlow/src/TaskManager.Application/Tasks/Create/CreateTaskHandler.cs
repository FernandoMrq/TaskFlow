using TaskManager.Application.Common;
using TaskManager.Application.DTOs;
using TaskManager.Application.Interfaces;
using TaskManager.Domain;
using DomainTask = TaskManager.Domain.Aggregates.Tasks.Task;

namespace TaskManager.Application.Tasks.Create;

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

        await _taskRepository.SaveAsync(task, cancellationToken);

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
