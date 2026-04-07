using System.Collections.Concurrent;
using TaskManager.Domain;
using DomainTask = TaskManager.Domain.Aggregates.Tasks.Task;
using DomainTaskStatus = TaskManager.Domain.ValueObjects.TaskStatus;

namespace TaskManager.Api.Tests.Fixtures;

public sealed class InMemoryTaskRepository : ITaskRepository
{
    private sealed class Entry
    {
        public required DomainTask Task { get; init; }
        public bool Deleted { get; set; }
    }

    private readonly ConcurrentDictionary<Guid, Entry> _tasks = new();

    public Task SaveAsync(DomainTask task, CancellationToken cancellationToken = default)
    {
        _tasks[task.Id] = new Entry { Task = task, Deleted = false };
        return Task.CompletedTask;
    }

    public Task<DomainTask?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        if (!_tasks.TryGetValue(id, out var entry) || entry.Deleted)
        {
            return Task.FromResult<DomainTask?>(null);
        }

        return Task.FromResult<DomainTask?>(entry.Task);
    }

    public Task<IReadOnlyList<DomainTask>> GetByUserIdPagedAsync(
        Guid userId,
        DomainTaskStatus? status,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _tasks.Values
            .Where(e => !e.Deleted && e.Task.UserId == userId)
            .Select(e => e.Task);

        if (status is not null)
        {
            query = query.Where(t => t.Status.Value == status.Value);
        }

        var ordered = query.OrderByDescending(t => t.CreatedAt).ToList();
        var offset = Math.Max(0, (page - 1) * pageSize);
        var slice = ordered.Skip(offset).Take(pageSize).ToList();
        return Task.FromResult<IReadOnlyList<DomainTask>>(slice);
    }

    public Task<int> CountByUserIdAsync(
        Guid userId,
        DomainTaskStatus? status,
        CancellationToken cancellationToken = default)
    {
        var query = _tasks.Values
            .Where(e => !e.Deleted && e.Task.UserId == userId)
            .Select(e => e.Task);

        if (status is not null)
        {
            query = query.Where(t => t.Status.Value == status.Value);
        }

        return Task.FromResult(query.Count());
    }

    public Task UpdateAsync(DomainTask task, CancellationToken cancellationToken = default)
    {
        _tasks[task.Id] = new Entry { Task = task, Deleted = false };
        return Task.CompletedTask;
    }

    public Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        if (_tasks.TryGetValue(id, out var entry))
        {
            entry.Deleted = true;
        }

        return Task.CompletedTask;
    }
}
