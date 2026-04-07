using FluentAssertions;
using TaskManager.Domain.ValueObjects;

namespace TaskManager.Domain.Tests;

public sealed class TaskDescriptionTests
{
    [Fact]
    public void Create_over_2000_chars_throws()
    {
        var act = () => TaskDescription.Create(new string('x', 2001));
        act.Should().Throw<DomainException>().WithMessage("*cannot exceed*");
    }

    [Fact]
    public void Create_null_is_valid()
    {
        var desc = TaskDescription.Create(null);
        desc.Value.Should().BeNull();
    }
}
