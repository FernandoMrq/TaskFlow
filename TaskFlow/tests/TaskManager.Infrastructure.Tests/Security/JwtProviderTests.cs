using System.IdentityModel.Tokens.Jwt;
using FluentAssertions;
using Microsoft.Extensions.Options;
using TaskManager.Infrastructure.Security;

namespace TaskManager.Infrastructure.Tests.Security;

public sealed class JwtProviderTests
{
    [Fact]
    public void CreateToken_exp_claim_matches_configured_expiry_minutes()
    {
        const int expiryMinutes = 60;
        var before = DateTime.UtcNow;
        var options = Options.Create(new JwtOptions
        {
            Issuer = "Test",
            Audience = "Test",
            SigningKey = "TaskFlow-dev-signing-key-must-be-32-bytes-min!!",
            ExpiryMinutes = expiryMinutes
        });
        var sut = new JwtProvider(options);

        var token = sut.CreateToken(Guid.NewGuid(), "jwt@example.com", "JWT Test");

        var handler = new JwtSecurityTokenHandler();
        var jwt = handler.ReadJwtToken(token);
        var exp = jwt.ValidTo;
        var expected = before.AddMinutes(expiryMinutes);
        exp.Should().BeCloseTo(expected, TimeSpan.FromSeconds(30));
    }
}
