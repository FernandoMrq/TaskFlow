using TaskManager.Application.Common;
using TaskManager.Application.DTOs;
using TaskManager.Domain;

namespace TaskManager.Application.Tasks.GetById;

public sealed class GetTaskHandler
{
    private readonly ITaskRepository _taskRepository;

    public GetTaskHandler(ITaskRepository taskRepository)
    {
        _taskRepository = taskRepository;
    }

    public async Task<Result<TaskDto>> HandleAsync(GetTaskQuery query, CancellationToken cancellationToken = default)
    {
        var task = await _taskRepository.GetByIdAsync(query.TaskId, cancellationToken);
        if (task is null)
        {
            return Result<TaskDto>.Fail(AppError.NotFound());
        }

        if (task.UserId != query.UserId)
        {
            return Result<TaskDto>.Fail(AppError.NotFound());
        }

        return Result<TaskDto>.Ok(TaskDto.FromDomain(task));
    }
}
