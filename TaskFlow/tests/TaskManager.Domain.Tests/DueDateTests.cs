using FluentAssertions;
using TaskManager.Domain.ValueObjects;

namespace TaskManager.Domain.Tests;

public sealed class DueDateTests
{
    [Fact]
    public void CreateForNew_yesterday_throws()
    {
        var yesterday = DateTime.UtcNow.Date.AddDays(-1);
        var act = () => DueDate.CreateForNew(yesterday);
        act.Should().Throw<DomainException>().WithMessage("*past*");
    }

    [Fact]
    public void CreateForNew_tomorrow_is_valid()
    {
        var tomorrow = DateTime.UtcNow.Date.AddDays(1);
        var due = DueDate.CreateForNew(tomorrow);
        due.Should().NotBeNull();
        due!.Value.Date.Should().Be(tomorrow.Date);
    }

    [Fact]
    public void CreateForNew_null_returns_null()
    {
        DueDate.CreateForNew(null).Should().BeNull();
    }

    [Fact]
    public void Reconstitute_yesterday_is_valid()
    {
        var yesterday = DateTime.UtcNow.Date.AddDays(-1);
        var due = DueDate.Reconstitute(yesterday);
        due.Should().NotBeNull();
    }

    [Fact]
    public void IsOverdue_true_for_past_date()
    {
        var past = DateTime.UtcNow.Date.AddDays(-2);
        var due = DueDate.Reconstitute(past);
        due!.IsOverdue.Should().BeTrue();
    }
}
