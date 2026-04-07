using TaskManager.Application.Common;
using TaskManager.Application.Interfaces;
using TaskManager.Domain;

namespace TaskManager.Application.Tasks.Delete;

public sealed class DeleteTaskHandler
{
    private readonly ITaskRepository _taskRepository;
    private readonly IDomainEventDispatcher _dispatcher;
    private readonly ITaskGrainSync _taskGrainSync;

    public DeleteTaskHandler(
        ITaskRepository taskRepository,
        IDomainEventDispatcher dispatcher,
        ITaskGrainSync taskGrainSync)
    {
        _taskRepository = taskRepository;
        _dispatcher = dispatcher;
        _taskGrainSync = taskGrainSync;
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

        // Dual-write ordering: domain first, persistence, then domain events and grain/stream hooks.
        foreach (var evt in task.DomainEvents)
        {
            await _dispatcher.DispatchAsync(evt, cancellationToken);
        }

        await _taskGrainSync.AfterTaskCommittedAsync(task.Id, cancellationToken);

        task.ClearDomainEvents();

        return Result.Ok();
    }
}
