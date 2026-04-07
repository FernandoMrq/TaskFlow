using FluentAssertions;
using DomainTaskStatus = TaskManager.Domain.ValueObjects.TaskStatus;

namespace TaskManager.Domain.Tests;

public sealed class InvalidStatusTransitionExceptionTests
{
    [Fact]
    public void Captures_from_and_to_statuses()
    {
        var ex = new InvalidStatusTransitionException(DomainTaskStatus.Todo, DomainTaskStatus.Done);

        ex.From.Should().Be(DomainTaskStatus.Todo);
        ex.To.Should().Be(DomainTaskStatus.Done);
        ex.Message.Should().ContainAll("Todo", "Done");
    }
}
