using FluentAssertions;
using TaskManager.Domain.ValueObjects;

namespace TaskManager.Domain.Tests;

public sealed class TaskTitleTests
{
    [Fact]
    public void Create_empty_throws()
    {
        var act = () => TaskTitle.Create("");
        act.Should().Throw<DomainException>().WithMessage("*Task title is required*");
    }

    [Fact]
    public void Create_whitespace_throws()
    {
        var act = () => TaskTitle.Create("   ");
        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void Create_over_200_chars_throws()
    {
        var act = () => TaskTitle.Create(new string('a', 201));
        act.Should().Throw<DomainException>().WithMessage("*cannot exceed*");
    }

    [Fact]
    public void Create_trims_value()
    {
        var title = TaskTitle.Create("  spaced  ");
        title.Value.Should().Be("spaced");
    }

    [Fact]
    public void Create_exactly_200_chars_succeeds()
    {
        var value = new string('a', 200);
        var title = TaskTitle.Create(value);
        title.Value.Should().Be(value);
    }
}
