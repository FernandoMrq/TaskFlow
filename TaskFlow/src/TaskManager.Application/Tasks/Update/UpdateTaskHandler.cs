using TaskManager.Application.Common;
using TaskManager.Application.DTOs;
using TaskManager.Domain;

namespace TaskManager.Application.Tasks.Update;

public sealed class UpdateTaskHandler
{
    private readonly ITaskRepository _taskRepository;
    private readonly IDomainEventDispatcher _dispatcher;

    public UpdateTaskHandler(ITaskRepository taskRepository, IDomainEventDispatcher dispatcher)
    {
        _taskRepository = taskRepository;
        _dispatcher = dispatcher;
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
            task.Update(command.Title, command.Description, command.DueDate);
        }
        catch (DomainException ex)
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
