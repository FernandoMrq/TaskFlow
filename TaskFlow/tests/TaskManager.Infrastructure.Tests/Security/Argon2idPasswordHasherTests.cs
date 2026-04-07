using FluentAssertions;
using TaskManager.Infrastructure.Security;

namespace TaskManager.Infrastructure.Tests.Security;

public sealed class Argon2idPasswordHasherTests
{
    private readonly Argon2idPasswordHasher _sut = new();

    [Fact]
    public void Hash_then_Verify_round_trips()
    {
        const string password = "correct-horse-battery-staple";

        var encoded = _sut.Hash(password);

        encoded.Should().NotBeNullOrEmpty();
        encoded.Should().Contain("argon2id");
        _sut.Verify(password, encoded).Should().BeTrue();
    }

    [Fact]
    public void Verify_wrong_password_returns_false()
    {
        var encoded = _sut.Hash("secret-one");

        _sut.Verify("secret-two", encoded).Should().BeFalse();
    }

    [Fact]
    public void Verify_tampered_encoding_returns_false()
    {
        var encoded = _sut.Hash("pw");
        var bad = encoded[..^1] + (encoded[^1] == 'a' ? 'b' : 'a');

        _sut.Verify("pw", bad).Should().BeFalse();
    }
}
