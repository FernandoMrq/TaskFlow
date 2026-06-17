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

    [Fact]
    public void Create_exactly_2000_chars_succeeds()
    {
        var value = new string('z', 2000);
        var desc = TaskDescription.Create(value);
        desc.Value.Should().Be(value);
    }

    [Fact]
    public void Create_trims_whitespace_only_to_empty_string()
    {
        var desc = TaskDescription.Create("   ");
        desc.Value.Should().BeEmpty();
    }
}
