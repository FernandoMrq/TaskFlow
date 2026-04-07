using TaskManager.Application.Common;
using TaskManager.Domain;

namespace TaskManager.Application.Tasks.Delete;

public sealed class DeleteTaskHandler
{
    private readonly ITaskRepository _taskRepository;
    private readonly IDomainEventDispatcher _dispatcher;

    public DeleteTaskHandler(ITaskRepository taskRepository, IDomainEventDispatcher dispatcher)
    {
        _taskRepository = taskRepository;
        _dispatcher = dispatcher;
    }

    public async Task<Result> HandleAsync(DeleteTaskCommand command, CancellationToken cancellationToken = default)
    {
        var task = await _taskRepository.GetByIdAsync(command.TaskId, cancellationToken);
        if (task is null)
        {
            return Result.Fail(AppError.NotFound());
        }

        if (task.UserId != command.UserId)
        {
            return Result.Fail(AppError.NotFound());
        }

        try
        {
            task.Delete();
        }
        catch (DomainException ex)
        {
            return Result.Fail(AppError.DomainRule(ex.Message));
        }

        await _taskRepository.DeleteAsync(task.Id, cancellationToken);

        foreach (var evt in task.DomainEvents)
        {
            await _dispatcher.DispatchAsync(evt, cancellationToken);
        }

        task.ClearDomainEvents();

        return Result.Ok();
    }
}
