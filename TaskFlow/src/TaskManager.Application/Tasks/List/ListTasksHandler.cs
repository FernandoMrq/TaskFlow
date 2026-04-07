using TaskManager.Application.Common;
using TaskManager.Application.DTOs;
using TaskManager.Domain;
using DomainTaskStatus = TaskManager.Domain.ValueObjects.TaskStatus;

namespace TaskManager.Application.Tasks.List;

public sealed class ListTasksHandler
{
    private readonly ITaskRepository _taskRepository;

    public ListTasksHandler(ITaskRepository taskRepository)
    {
        _taskRepository = taskRepository;
    }

    public async Task<Result<PagedResult<TaskSummaryDto>>> HandleAsync(
        ListTasksQuery query,
        CancellationToken cancellationToken = default)
    {
        DomainTaskStatus? status = null;
        if (!string.IsNullOrWhiteSpace(query.StatusFilter))
        {
            if (!DomainTaskStatus.TryFrom(query.StatusFilter.Trim(), out var parsed) || parsed is null)
            {
                return Result<PagedResult<TaskSummaryDto>>.Fail(
                    AppError.Validation("Invalid task status filter."));
            }

            status = parsed;
        }

        var total = await _taskRepository.CountByUserIdAsync(query.UserId, status, cancellationToken);
        var tasks = await _taskRepository.GetByUserIdPagedAsync(
            query.UserId,
            status,
            query.Page,
            query.PageSize,
            cancellationToken);

        var items = tasks.Select(TaskSummaryDto.FromDomain).ToList();

        var paged = new PagedResult<TaskSummaryDto>
        {
            Items = items,
            TotalCount = total,
            Page = query.Page,
            PageSize = query.PageSize
        };

        return Result<PagedResult<TaskSummaryDto>>.Ok(paged);
    }
}
