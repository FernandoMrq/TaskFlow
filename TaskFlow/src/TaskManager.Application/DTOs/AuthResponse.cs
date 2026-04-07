namespace TaskManager.Application.DTOs;

public sealed class AuthResponse
{
    public required string Token { get; init; }

    public required Guid UserId { get; init; }

    public required string Email { get; init; }

    public required string Name { get; init; }
}
