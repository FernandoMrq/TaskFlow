using FluentAssertions;
using TaskManager.Domain;
using DomainTask = TaskManager.Domain.Aggregates.Tasks.Task;
using DomainTaskStatus = TaskManager.Domain.ValueObjects.TaskStatus;

namespace TaskManager.Domain.Tests;

public sealed class TaskAggregateTests
{
    [Fact]
    public void Create_returns_todo_and_raises_TaskCreatedEvent()
    {
        var userId = Guid.NewGuid();

        var task = DomainTask.Create(userId, "My task", null, null);

        task.Status.Should().Be(DomainTaskStatus.Todo);
        task.DomainEvents.Should().ContainSingle().Which.Should().BeOfType<TaskCreatedEvent>()
            .Which.Title.Should().Be("My task");
    }

    [Fact]
    public void Create_empty_title_throws()
    {
        var act = () => DomainTask.Create(Guid.NewGuid(), "", null, null);
        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void Create_title_at_domain_max_length_succeeds()
    {
        var title = new string('x', 200);
        var task = DomainTask.Create(Guid.NewGuid(), title, null, null);
        task.Title.Value.Should().HaveLength(200);
    }

    [Fact]
    public void Create_description_at_domain_max_length_succeeds()
    {
        var description = new string('d', 2000);
        var task = DomainTask.Create(Guid.NewGuid(), "t", description, null);
        task.Description.Value.Should().HaveLength(2000);
    }

    [Fact]
    public void Create_past_dueDate_throws()
    {
        var past = DateTime.UtcNow.Date.AddDays(-1);
        var act = () => DomainTask.Create(Guid.NewGuid(), "t", null, past);
        act.Should().Throw<DomainException>().WithMessage("*past*");
    }

    [Fact]
    public void ChangeStatus_Todo_to_InProgress_is_valid_and_raises_event()
    {
        var task = DomainTask.Create(Guid.NewGuid(), "t", null, null);
        task.ClearDomainEvents();

        task.ChangeStatus(DomainTaskStatus.InProgress);

        task.Status.Should().Be(DomainTaskStatus.InProgress);
        task.DomainEvents.Should().ContainSingle().Which.Should().BeOfType<TaskStatusChangedEvent>()
            .Which.Should().Match<TaskStatusChangedEvent>(e =>
                e.PreviousStatus == nameof(DomainTaskStatus.Todo) && e.NewStatus == nameof(DomainTaskStatus.InProgress));
    }

    [Fact]
    public void ChangeStatus_Todo_to_Done_throws_InvalidStatusTransitionException()
    {
        var task = DomainTask.Create(Guid.NewGuid(), "t", null, null);

        var act = () => task.ChangeStatus(DomainTaskStatus.Done);

        act.Should().Throw<InvalidStatusTransitionException>();
    }

    [Fact]
    public void ChangeStatus_InProgress_to_Done_is_valid()
    {
        var task = DomainTask.Create(Guid.NewGuid(), "t", null, null);
        task.ChangeStatus(DomainTaskStatus.InProgress);
        task.ClearDomainEvents();

        task.ChangeStatus(DomainTaskStatus.Done);

        task.Status.Should().Be(DomainTaskStatus.Done);
        task.DomainEvents.Should().ContainSingle().Which.Should().BeOfType<TaskStatusChangedEvent>()
            .Which.NewStatus.Should().Be(nameof(DomainTaskStatus.Done));
    }

    [Fact]
    public void ChangeStatus_InProgress_to_Todo_reopen_is_valid()
    {
        var task = DomainTask.Create(Guid.NewGuid(), "t", null, null);
        task.ChangeStatus(DomainTaskStatus.InProgress);
        task.ClearDomainEvents();

        task.ChangeStatus(DomainTaskStatus.Todo);

        task.Status.Should().Be(DomainTaskStatus.Todo);
    }

    [Fact]
    public void ChangeStatus_from_Done_throws_InvalidStatusTransitionException()
    {
        var task = DomainTask.Create(Guid.NewGuid(), "t", null, null);
        task.ChangeStatus(DomainTaskStatus.InProgress);
        task.ChangeStatus(DomainTaskStatus.Done);

        var act = () => task.ChangeStatus(DomainTaskStatus.Todo);

        act.Should().Throw<InvalidStatusTransitionException>();
    }

    [Fact]
    public void Update_when_Done_throws_immutable()
    {
        var task = DomainTask.Create(Guid.NewGuid(), "t", null, null);
        task.ChangeStatus(DomainTaskStatus.InProgress);
        task.ChangeStatus(DomainTaskStatus.Done);

        var act = () => task.Update("x", null, null);

        act.Should().Throw<DomainException>().WithMessage("*immutable*");
    }

    [Fact]
    public void Delete_when_Done_throws()
    {
        var task = DomainTask.Create(Guid.NewGuid(), "t", null, null);
        task.ChangeStatus(DomainTaskStatus.InProgress);
        task.ChangeStatus(DomainTaskStatus.Done);

        var act = () => task.Delete();

        act.Should().Throw<DomainException>().WithMessage("*cannot be deleted*");
    }

    [Fact]
    public void IsOverdue_true_for_Todo_with_past_due()
    {
        var yesterday = DateTime.UtcNow.Date.AddDays(-1);
        var task = DomainTask.Reconstitute(
            Guid.NewGuid(),
            Guid.NewGuid(),
            "t",
            null,
            nameof(DomainTaskStatus.Todo),
            yesterday,
            DateTime.UtcNow.AddDays(-2),
            DateTime.UtcNow.AddDays(-2));

        task.IsOverdue.Should().BeTrue();
    }

    [Fact]
    public void IsOverdue_false_for_Done_with_past_due()
    {
        var yesterday = DateTime.UtcNow.Date.AddDays(-1);
        var task = DomainTask.Reconstitute(
            Guid.NewGuid(),
            Guid.NewGuid(),
            "t",
            null,
            nameof(DomainTaskStatus.Done),
            yesterday,
            DateTime.UtcNow.AddDays(-2),
            DateTime.UtcNow.AddDays(-2));

        task.IsOverdue.Should().BeFalse();
    }
}
