namespace TaskManager.Domain;

public readonly record struct TaskListSort(TaskSortField Field, bool Descending)
{
    public static TaskListSort Default => new(TaskSortField.CreatedAt, Descending: true);
}
