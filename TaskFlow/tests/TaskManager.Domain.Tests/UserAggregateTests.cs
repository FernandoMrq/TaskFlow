using FluentAssertions;
using TaskManager.Domain.Aggregates.Users;

namespace TaskManager.Domain.Tests;

public sealed class UserAggregateTests
{
    [Fact]
    public void Create_invalid_email_throws()
    {
        var act = () => User.Create("not-an-email", "Name", "hash");
        act.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_empty_name_throws(string name)
    {
        var act = () => User.Create("a@b.com", name, "hash");
        act.Should().Throw<DomainException>().WithMessage("*Name is required*");
    }

    [Fact]
    public void Create_valid_raises_UserCreatedEvent()
    {
        var user = User.Create("user@example.com", "User Name", "hash");

        user.Email.Value.Should().Be("user@example.com");
        user.DomainEvents.Should().ContainSingle().Which.Should().BeOfType<UserCreatedEvent>();
    }
}
