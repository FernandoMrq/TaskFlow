using TaskManager.Application.Common;
using TaskManager.Application.DTOs;
using TaskManager.Application.Interfaces;
using TaskManager.Domain;
using TaskManager.Domain.Aggregates.Users;
using TaskManager.Domain.ValueObjects;

namespace TaskManager.Application.Auth.Register;

public sealed class RegisterHandler
{
    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IJwtProvider _jwtProvider;
    private readonly IDomainEventDispatcher _dispatcher;

    public RegisterHandler(
        IUserRepository userRepository,
        IPasswordHasher passwordHasher,
        IJwtProvider jwtProvider,
        IDomainEventDispatcher dispatcher)
    {
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
        _jwtProvider = jwtProvider;
        _dispatcher = dispatcher;
    }

    public async Task<Result<AuthResponse>> HandleAsync(RegisterCommand command, CancellationToken cancellationToken = default)
    {
        Email email;
        try
        {
            email = Email.Create(command.Email);
        }
        catch (DomainException ex)
        {
            return Result<AuthResponse>.Fail(AppError.Validation(ex.Message));
        }

        if (await _userRepository.ExistsByEmailAsync(email.Value, cancellationToken))
        {
            return Result<AuthResponse>.Fail(AppError.Conflict("Email is already registered."));
        }

        var hash = _passwordHasher.Hash(command.Password);
        User user;
        try
        {
            user = User.Create(command.Email, command.Name, hash);
        }
        catch (DomainException ex)
        {
            return Result<AuthResponse>.Fail(AppError.Validation(ex.Message));
        }

        await _userRepository.SaveAsync(user, cancellationToken);

        foreach (var evt in user.DomainEvents)
        {
            await _dispatcher.DispatchAsync(evt, cancellationToken);
        }

        user.ClearDomainEvents();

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
