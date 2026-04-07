namespace TaskManager.Application.Auth.Register;

public sealed class RegisterCommand
{
    public required string Email { get; init; }

    public required string Password { get; init; }

    public required string Name { get; init; }
}
