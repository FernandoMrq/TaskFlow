namespace TaskManager.Domain;

/// <summary>
/// Whitelisted columns for task list ordering (maps to SQL in the repository; avoids dynamic ORDER BY injection).
/// </summary>
public enum TaskSortField
{
    CreatedAt,
    UpdatedAt,
    DueDate,
    Title,
    Status
}
