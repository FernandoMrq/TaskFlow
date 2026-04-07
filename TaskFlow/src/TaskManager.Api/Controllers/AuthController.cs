using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskManager.Api.Contracts;
using TaskManager.Api.Infrastructure;
using TaskManager.Application.Auth.Login;
using TaskManager.Application.Auth.Register;
using TaskManager.Application.DTOs;

namespace TaskManager.Api.Controllers;

[ApiController]
[Route("api/auth")]
[AllowAnonymous]
public sealed class AuthController : ControllerBase
{
    private readonly RegisterHandler _register;
    private readonly LoginHandler _login;

    public AuthController(RegisterHandler register, LoginHandler login)
    {
        _register = register;
        _login = login;
    }

    [HttpPost("register")]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Register([FromBody] RegisterRequest body, CancellationToken cancellationToken)
    {
        var result = await _register.HandleAsync(
            new RegisterCommand
            {
                Email = body.Email,
                Password = body.Password,
                Name = body.Name
            },
            cancellationToken).ConfigureAwait(false);

        return this.ToActionResult(result, r => Ok(r));
    }

    [HttpPost("login")]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login([FromBody] LoginRequest body, CancellationToken cancellationToken)
    {
        var result = await _login.HandleAsync(
            new LoginCommand
            {
                Email = body.Email,
                Password = body.Password
            },
            cancellationToken).ConfigureAwait(false);

        return this.ToActionResult(result, r => Ok(r));
    }
}
