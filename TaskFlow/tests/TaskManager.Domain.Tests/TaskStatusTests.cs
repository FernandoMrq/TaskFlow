using FluentAssertions;

namespace TaskManager.Domain.Tests;

public sealed class TaskStatusTests
{
    public static TheoryData<TaskStatus, TaskStatus, bool> TransitionMatrix => new()
    {
        { TaskStatus.Todo, TaskStatus.Todo, false },
        { TaskStatus.Todo, TaskStatus.InProgress, true },
        { TaskStatus.Todo, TaskStatus.Done, false },
        { TaskStatus.InProgress, TaskStatus.Todo, true },
        { TaskStatus.InProgress, TaskStatus.InProgress, false },
        { TaskStatus.InProgress, TaskStatus.Done, true },
        { TaskStatus.Done, TaskStatus.Todo, false },
        { TaskStatus.Done, TaskStatus.InProgress, false },
        { TaskStatus.Done, TaskStatus.Done, false },
    };

    [Fact]
    public void AllValues_contains_exactly_defined_statuses_in_stable_order()
    {
        TaskStatus.AllValues.Should().HaveCount(3);
        TaskStatus.AllValues.Should().ContainInOrder(TaskStatus.Todo, TaskStatus.InProgress, TaskStatus.Done);
    }

    [Theory]
    [MemberData(nameof(TransitionMatrix))]
    public void CanTransitionTo_matches_sdd_state_machine(TaskStatus from, TaskStatus to, bool expected)
    {
        from.CanTransitionTo(to).Should().Be(expected);
    }

    [Fact]
    public void CanTransitionTo_throws_when_target_is_null()
    {
        var act = () => TaskStatus.Todo.CanTransitionTo(null!);
        act.Should().Throw<ArgumentNullException>().WithParameterName("target");
    }

    [Theory]
    [InlineData(nameof(TaskStatus.Todo))]
    [InlineData(nameof(TaskStatus.InProgress))]
    [InlineData(nameof(TaskStatus.Done))]
    public void From_parses_defined_names(string name)
    {
        var status = TaskStatus.From(name);
        status.ToString().Should().Be(name);
    }

    [Fact]
    public void From_is_case_sensitive()
    {
        var act = () => TaskStatus.From("todo");
        act.Should().Throw<ArgumentException>().WithParameterName("value");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void From_rejects_null_or_whitespace(string? value)
    {
        var act = () => TaskStatus.From(value!);
        act.Should().Throw<ArgumentException>().WithParameterName("value");
    }

    [Fact]
    public void From_rejects_unknown_value()
    {
        var act = () => TaskStatus.From("Blocked");
        act.Should().Throw<ArgumentException>().WithMessage("*Unknown task status*").WithParameterName("value");
    }

    [Fact]
    public void TaskStatus_value_equality_matches_value_object_semantics()
    {
        TaskStatus.From(nameof(TaskStatus.Todo)).Should().Be(TaskStatus.Todo);
        (TaskStatus.Todo == TaskStatus.From(nameof(TaskStatus.Todo))).Should().BeTrue();
    }
}
