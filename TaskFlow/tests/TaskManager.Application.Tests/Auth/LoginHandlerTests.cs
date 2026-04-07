using FluentAssertions;
using Moq;
using TaskManager.Application.Auth.Login;
using TaskManager.Application.Common;
using TaskManager.Application.Interfaces;
using TaskManager.Domain;
using TaskManager.Domain.Aggregates.Users;
using DomainUser = TaskManager.Domain.Aggregates.Users.User;

namespace TaskManager.Application.Tests.Auth;

public sealed class LoginHandlerTests
{
    private readonly Mock<IUserRepository> _users = new();
    private readonly Mock<IPasswordHasher> _hasher = new();
    private readonly Mock<IJwtProvider> _jwt = new();

    private LoginHandler CreateSut() => new(_users.Object, _hasher.Object, _jwt.Object);

    [Fact]
    public async Task HandleAsync_InvalidEmailFormat_ReturnsUnauthorized()
    {
        var sut = CreateSut();
        var result = await sut.HandleAsync(new LoginCommand { Email = "bad", Password = "pw" });

        result.IsSuccess.Should().BeFalse();
        result.Error!.Type.Should().Be(ErrorType.Unauthorized);
        result.Error.Message.Should().Be(AppError.Unauthorized().Message);
        _users.Verify(x => x.GetByEmailAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task HandleAsync_ValidCredentials_ReturnsOkWithToken()
    {
        var user = User.Create("login@example.com", "L", "stored-hash");
        user.ClearDomainEvents();

        _users.Setup(x => x.GetByEmailAsync("login@example.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        _hasher.Setup(x => x.Verify("pw", "stored-hash")).Returns(true);
        _jwt.Setup(x => x.CreateToken(user.Id, user.Email.Value, user.Name)).Returns("jwt-token");

        var sut = CreateSut();
        var result = await sut.HandleAsync(new LoginCommand { Email = "login@example.com", Password = "pw" });

        result.IsSuccess.Should().BeTrue();
        result.Value!.Token.Should().Be("jwt-token");
    }

    [Fact]
    public async Task HandleAsync_WrongPassword_ReturnsUnauthorized()
    {
        var user = User.Create("u@example.com", "U", "stored-hash");
        user.ClearDomainEvents();

        _users.Setup(x => x.GetByEmailAsync("u@example.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        _hasher.Setup(x => x.Verify("bad", "stored-hash")).Returns(false);

        var sut = CreateSut();
        var result = await sut.HandleAsync(new LoginCommand { Email = "u@example.com", Password = "bad" });

        result.IsSuccess.Should().BeFalse();
        result.Error!.Type.Should().Be(ErrorType.Unauthorized);
        result.Error.Message.Should().Be(AppError.Unauthorized().Message);
    }

    [Fact]
    public async Task HandleAsync_UnknownEmail_ReturnsUnauthorized()
    {
        _users.Setup(x => x.GetByEmailAsync("missing@example.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync((DomainUser?)null);

        var sut = CreateSut();
        var result = await sut.HandleAsync(new LoginCommand { Email = "missing@example.com", Password = "x" });

        result.IsSuccess.Should().BeFalse();
        result.Error!.Type.Should().Be(ErrorType.Unauthorized);
        result.Error.Message.Should().Be(AppError.Unauthorized().Message);
    }

    [Fact]
    public async Task HandleAsync_UnknownEmail_UsesSameUnauthorizedMessageAsWrongPassword()
    {
        var expected = AppError.Unauthorized().Message;

        _users.Setup(x => x.GetByEmailAsync("missing@example.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync((DomainUser?)null);
        var unknown = await CreateSut().HandleAsync(new LoginCommand { Email = "missing@example.com", Password = "x" });

        var user = User.Create("wrong@example.com", "W", "stored");
        user.ClearDomainEvents();
        _users.Setup(x => x.GetByEmailAsync("wrong@example.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        _hasher.Setup(x => x.Verify(It.IsAny<string>(), "stored")).Returns(false);
        var wrongPw = await CreateSut().HandleAsync(new LoginCommand { Email = "wrong@example.com", Password = "nope" });

        unknown.Error!.Message.Should().Be(expected);
        wrongPw.Error!.Message.Should().Be(expected);
        unknown.Error!.Message.Should().Be(wrongPw.Error!.Message);
    }
}
