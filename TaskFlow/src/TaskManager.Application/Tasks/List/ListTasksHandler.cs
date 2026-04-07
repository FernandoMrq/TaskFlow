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

        if (!TryResolveSort(query.SortBy, query.SortDir, out var sort, out var sortError))
        {
            return Result<PagedResult<TaskSummaryDto>>.Fail(AppError.Validation(sortError!));
        }

        var total = await _taskRepository.CountByUserIdAsync(query.UserId, status, cancellationToken);
        var tasks = await _taskRepository.GetByUserIdPagedAsync(
            query.UserId,
            status,
            query.Page,
            query.PageSize,
            sort,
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

    private static bool TryResolveSort(
        string? sortBy,
        string? sortDir,
        out TaskListSort sort,
        out string? errorMessage)
    {
        sort = TaskListSort.Default;
        errorMessage = null;

        var hasBy = !string.IsNullOrWhiteSpace(sortBy);
        var hasDir = !string.IsNullOrWhiteSpace(sortDir);

        if (!hasBy && !hasDir)
        {
            return true;
        }

        TaskSortField field = TaskSortField.CreatedAt;
        if (hasBy)
        {
            var key = sortBy!.Trim();
            if (string.Equals(key, "createdAt", StringComparison.OrdinalIgnoreCase))
            {
                field = TaskSortField.CreatedAt;
            }
            else if (string.Equals(key, "updatedAt", StringComparison.OrdinalIgnoreCase))
            {
                field = TaskSortField.UpdatedAt;
            }
            else if (string.Equals(key, "dueDate", StringComparison.OrdinalIgnoreCase))
            {
                field = TaskSortField.DueDate;
            }
            else if (string.Equals(key, "title", StringComparison.OrdinalIgnoreCase))
            {
                field = TaskSortField.Title;
            }
            else if (string.Equals(key, "status", StringComparison.OrdinalIgnoreCase))
            {
                field = TaskSortField.Status;
            }
            else
            {
                errorMessage = "Invalid sort field.";
                return false;
            }
        }

        var descending = true;
        if (hasDir)
        {
            var d = sortDir!.Trim();
            if (string.Equals(d, "asc", StringComparison.OrdinalIgnoreCase))
            {
                descending = false;
            }
            else if (string.Equals(d, "desc", StringComparison.OrdinalIgnoreCase))
            {
                descending = true;
            }
            else
            {
                errorMessage = "Invalid sort direction.";
                return false;
            }
        }

        sort = new TaskListSort(field, descending);
        return true;
    }
}
