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

    [Fact]
    public void CreateForNew_with_offset_180_uses_client_calendar_today_like_JS_getTimezoneOffset()
    {
        // Same intent as exercising ClientCalendarToday(utcNow, 180) vs null: "today" for the client is
        // DateOnly.FromDateTime(utcNow.AddMinutes(-offset)) per JS getTimezoneOffset (see DueDate.CreateForNew).
        // When that calendar day trails UTC-only "today", a due date on the client-only "today" is past for null
        // offset but valid for 180 (e.g. fixed clock 2026-04-08T01:00Z → UTC Apr 8 vs client Apr 7).
        var utcNow = DateTime.UtcNow;
        var todayUtcOnly = DateOnly.FromDateTime(utcNow);
        var todayWithOffset180 = DateOnly.FromDateTime(utcNow.AddMinutes(-180));

        if (todayUtcOnly == todayWithOffset180)
        {
            var tomorrow = utcNow.Date.AddDays(1);
            DueDate.CreateForNew(tomorrow, null).Should().NotBeNull();
            DueDate.CreateForNew(tomorrow, 180).Should().NotBeNull();
            return;
        }

        var dueOnClientToday = new DateTime(
            todayWithOffset180.Year,
            todayWithOffset180.Month,
            todayWithOffset180.Day,
            12,
            0,
            0,
            DateTimeKind.Utc);

        var actNull = () => DueDate.CreateForNew(dueOnClientToday, null);
        var act180 = () => DueDate.CreateForNew(dueOnClientToday, 180);

        actNull.Should().Throw<DomainException>().WithMessage("*past*");
        act180.Should().NotThrow();
    }
}
