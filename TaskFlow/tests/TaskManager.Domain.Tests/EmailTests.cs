using FluentAssertions;
using TaskManager.Domain.ValueObjects;

namespace TaskManager.Domain.Tests;

public sealed class EmailTests
{
    [Fact]
    public void Create_invalid_throws()
    {
        var act = () => Email.Create("invalido");
        act.Should().Throw<DomainException>().WithMessage("*Invalid email*");
    }

    [Fact]
    public void Create_normalizes_to_lowercase()
    {
        var email = Email.Create("A@B.COM");
        email.Value.Should().Be("a@b.com");
    }
}
