using FluentAssertions;

namespace TaskManager.Domain.Tests;

public sealed class InvalidStatusTransitionExceptionTests
{
    [Fact]
    public void Captures_from_and_to_statuses()
    {
        var ex = new InvalidStatusTransitionException(TaskStatus.Todo, TaskStatus.Done);

        ex.From.Should().Be(TaskStatus.Todo);
        ex.To.Should().Be(TaskStatus.Done);
        ex.Message.Should().ContainAll("Todo", "Done");
    }
}
