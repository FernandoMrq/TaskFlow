using FluentAssertions;
using Orleans.Streams;
using TaskManager.Infrastructure.Events;
using TaskManager.Infrastructure.Grains;
using DomainTask = TaskManager.Domain.Aggregates.Tasks.Task;
using DomainTaskStatus = TaskManager.Domain.ValueObjects.TaskStatus;

namespace TaskManager.Infrastructure.Tests;

public sealed class TaskSnapshotTests
{
    [Fact]
    public void FromDomain_ToDomain_round_trips()
    {
        var userId = Guid.NewGuid();
        var task = DomainTask.Create(userId, "Title", "Desc", null);

        var snapshot = TaskSnapshot.FromDomain(task);
        var restored = snapshot.ToDomain();

        restored.Id.Should().Be(task.Id);
        restored.UserId.Should().Be(task.UserId);
        restored.Title.Value.Should().Be(task.Title.Value);
        restored.Description.Value.Should().Be(task.Description.Value);
        restored.Status.Should().Be(DomainTaskStatus.Todo);
    }

    [Fact]
    public void StreamId_for_task_events_uses_namespace_and_user_key()
    {
        var userId = Guid.Parse("a1b2c3d4-e5f6-4a5b-8c9d-0e1f2a3b4c5d");
        var streamId = StreamId.Create(OrleansStreamDomainEventDispatcher.StreamNamespace, userId.ToString("N"));

        streamId.GetNamespace().Should().Be(OrleansStreamDomainEventDispatcher.StreamNamespace);
        streamId.GetKeyAsString().Should().Be(userId.ToString("N"));
    }
}
