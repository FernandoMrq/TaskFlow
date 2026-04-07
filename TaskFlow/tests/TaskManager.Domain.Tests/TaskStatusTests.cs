using FluentAssertions;
using DomainTaskStatus = TaskManager.Domain.ValueObjects.TaskStatus;

namespace TaskManager.Domain.Tests;

public sealed class TaskStatusTests
{
    public static TheoryData<DomainTaskStatus, DomainTaskStatus, bool> TransitionMatrix => new()
    {
        { DomainTaskStatus.Todo, DomainTaskStatus.Todo, false },
        { DomainTaskStatus.Todo, DomainTaskStatus.InProgress, true },
        { DomainTaskStatus.Todo, DomainTaskStatus.Done, false },
        { DomainTaskStatus.InProgress, DomainTaskStatus.Todo, true },
        { DomainTaskStatus.InProgress, DomainTaskStatus.InProgress, false },
        { DomainTaskStatus.InProgress, DomainTaskStatus.Done, true },
        { DomainTaskStatus.Done, DomainTaskStatus.Todo, false },
        { DomainTaskStatus.Done, DomainTaskStatus.InProgress, false },
        { DomainTaskStatus.Done, DomainTaskStatus.Done, false },
    };

    [Fact]
    public void AllValues_contains_exactly_defined_statuses_in_stable_order()
    {
        DomainTaskStatus.AllValues.Should().HaveCount(3);
        DomainTaskStatus.AllValues.Should().ContainInOrder(DomainTaskStatus.Todo, DomainTaskStatus.InProgress, DomainTaskStatus.Done);
    }

    [Theory]
    [MemberData(nameof(TransitionMatrix))]
    public void CanTransitionTo_matches_sdd_state_machine(DomainTaskStatus from, DomainTaskStatus to, bool expected)
    {
        from.CanTransitionTo(to).Should().Be(expected);
    }

    [Fact]
    public void CanTransitionTo_throws_when_target_is_null()
    {
        var act = () => DomainTaskStatus.Todo.CanTransitionTo(null!);
        act.Should().Throw<ArgumentNullException>().WithParameterName("target");
    }

    [Theory]
    [InlineData(nameof(DomainTaskStatus.Todo))]
    [InlineData(nameof(DomainTaskStatus.InProgress))]
    [InlineData(nameof(DomainTaskStatus.Done))]
    public void From_parses_defined_names(string name)
    {
        var status = DomainTaskStatus.From(name);
        status.ToString().Should().Be(name);
    }

    [Fact]
    public void From_is_case_sensitive()
    {
        var act = () => DomainTaskStatus.From("todo");
        act.Should().Throw<DomainException>().WithMessage("*Unknown task status*");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void From_rejects_null_or_whitespace(string? value)
    {
        var act = () => DomainTaskStatus.From(value!);
        act.Should().Throw<DomainException>().WithMessage("*Task status value is required*");
    }

    [Fact]
    public void From_rejects_unknown_value()
    {
        var act = () => DomainTaskStatus.From("Blocked");
        act.Should().Throw<DomainException>().WithMessage("*Unknown task status*");
    }

    [Fact]
    public void From_rejects_invalid_status_per_sdd()
    {
        var act = () => DomainTaskStatus.From("Invalido");
        act.Should().Throw<DomainException>().WithMessage("*Unknown task status*");
    }

    [Fact]
    public void TaskStatus_value_equality_matches_value_object_semantics()
    {
        DomainTaskStatus.From(nameof(DomainTaskStatus.Todo)).Should().Be(DomainTaskStatus.Todo);
        (DomainTaskStatus.Todo == DomainTaskStatus.From(nameof(DomainTaskStatus.Todo))).Should().BeTrue();
    }

    [Fact]
    public void TryFrom_returns_false_for_unknown()
    {
        DomainTaskStatus.TryFrom("Cancelled", out var status).Should().BeFalse();
        status.Should().BeNull();
    }

    [Fact]
    public void TryFrom_parses_defined_status()
    {
        DomainTaskStatus.TryFrom(nameof(DomainTaskStatus.Todo), out var status).Should().BeTrue();
        status.Should().Be(DomainTaskStatus.Todo);
    }
}
