using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using TaskManager.Application.Interfaces;

namespace TaskManager.Infrastructure.Security;

/// <summary>
/// Issues signed JWT access tokens for authenticated users (HS256, symmetric key from configuration).
/// </summary>
/// <remarks>
/// Claims include <c>sub</c> (user id), email, name, and <see cref="ClaimTypes.NameIdentifier"/> for framework compatibility.
/// </remarks>
public sealed class JwtProvider : IJwtProvider
{
    private readonly JwtOptions _options;

    public JwtProvider(IOptions<JwtOptions> options)
    {
        _options = options.Value;
    }

    /// <summary>
    /// Creates a bearer token for the given user identity.
    /// </summary>
    /// <param name="userId">Subject id; emitted as <c>sub</c>.</param>
    /// <param name="email">Email claim.</param>
    /// <param name="name">Display name claim.</param>
    /// <returns>Compact serialized JWT string.</returns>
    public string CreateToken(Guid userId, string email, string name)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.SigningKey));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, userId.ToString()),
            new Claim(JwtRegisteredClaimNames.Email, email),
            new Claim(JwtRegisteredClaimNames.Name, name),
            new Claim(ClaimTypes.NameIdentifier, userId.ToString())
        };

        var token = new JwtSecurityToken(
            issuer: _options.Issuer,
            audience: _options.Audience,
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(_options.ExpiryMinutes),
            signingCredentials: creds);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
