using TaskManager.Application.Common;
using TaskManager.Application.DTOs;
using TaskManager.Application.Interfaces;
using TaskManager.Domain;
using TaskManager.Domain.ValueObjects;

namespace TaskManager.Application.Auth.Login;

public sealed class LoginHandler
{
    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IJwtProvider _jwtProvider;

    public LoginHandler(
        IUserRepository userRepository,
        IPasswordHasher passwordHasher,
        IJwtProvider jwtProvider)
    {
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
        _jwtProvider = jwtProvider;
    }

    public async Task<Result<AuthResponse>> HandleAsync(LoginCommand command, CancellationToken cancellationToken = default)
    {
        Email email;
        try
        {
            email = Email.Create(command.Email);
        }
        catch (DomainException)
        {
            return Result<AuthResponse>.Fail(AppError.Unauthorized());
        }

        var user = await _userRepository.GetByEmailAsync(email.Value, cancellationToken);
        if (user is null)
        {
            return Result<AuthResponse>.Fail(AppError.Unauthorized());
        }

        if (!_passwordHasher.Verify(command.Password, user.PasswordHash))
        {
            return Result<AuthResponse>.Fail(AppError.Unauthorized());
        }

        var token = _jwtProvider.CreateToken(user.Id, user.Email.Value, user.Name);

        return Result<AuthResponse>.Ok(new AuthResponse
        {
            Token = token,
            UserId = user.Id,
            Email = user.Email.Value,
            Name = user.Name
        });
    }
}
