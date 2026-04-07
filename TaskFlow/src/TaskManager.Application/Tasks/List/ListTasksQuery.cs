namespace TaskManager.Application.Tasks.List;

public sealed class ListTasksQuery
{
    public required Guid UserId { get; init; }

    public string? StatusFilter { get; init; }

    public int Page { get; init; } = 1;

    public int PageSize { get; init; } = 20;

    public string? SortBy { get; init; }

    public string? SortDir { get; init; }
}
