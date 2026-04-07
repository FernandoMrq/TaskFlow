using FluentAssertions;
using Moq;
using TaskManager.Application.Auth.Register;
using TaskManager.Application.Common;
using TaskManager.Application.DTOs;
using TaskManager.Application.Interfaces;
using TaskManager.Domain;
using TaskManager.Domain.Aggregates.Users;
using DomainUser = TaskManager.Domain.Aggregates.Users.User;

namespace TaskManager.Application.Tests.Auth;

public sealed class RegisterHandlerTests
{
    private readonly Mock<IUserRepository> _users = new();
    private readonly Mock<IPasswordHasher> _hasher = new();
    private readonly Mock<IJwtProvider> _jwt = new();
    private readonly Mock<IDomainEventDispatcher> _dispatcher = new();

    private RegisterHandler CreateSut() =>
        new(_users.Object, _hasher.Object, _jwt.Object, _dispatcher.Object);

    [Fact]
    public async Task HandleAsync_ValidData_ReturnsOk()
    {
        _users.Setup(x => x.ExistsByEmailAsync("a@b.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        _hasher.Setup(x => x.Hash("secret")).Returns("hash");
        _jwt.Setup(x => x.CreateToken(It.IsAny<Guid>(), "a@b.com", "Alice")).Returns("token");

        var sut = CreateSut();
        var result = await sut.HandleAsync(new RegisterCommand
        {
            Email = "a@b.com",
            Password = "secret",
            Name = "Alice"
        });

        result.IsSuccess.Should().BeTrue();
        result.Value!.Token.Should().Be("token");
        result.Value.Email.Should().Be("a@b.com");
        result.Value.Name.Should().Be("Alice");

        _users.Verify(x => x.SaveAsync(It.IsAny<DomainUser>(), It.IsAny<CancellationToken>()), Times.Once);
        _dispatcher.Verify(x => x.DispatchAsync(It.IsAny<DomainEvent>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task HandleAsync_DuplicateEmail_ReturnsConflict()
    {
        _users.Setup(x => x.ExistsByEmailAsync("dup@b.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var sut = CreateSut();
        var result = await sut.HandleAsync(new RegisterCommand
        {
            Email = "dup@b.com",
            Password = "secret",
            Name = "Bob"
        });

        result.IsSuccess.Should().BeFalse();
        result.Error!.Type.Should().Be(ErrorType.Conflict);
        _users.Verify(x => x.SaveAsync(It.IsAny<DomainUser>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task HandleAsync_InvalidEmail_ReturnsValidation()
    {
        var sut = CreateSut();
        var result = await sut.HandleAsync(new RegisterCommand
        {
            Email = "not-an-email",
            Password = "secret",
            Name = "Bob"
        });

        result.IsSuccess.Should().BeFalse();
        result.Error!.Type.Should().Be(ErrorType.Validation);
        _users.Verify(x => x.ExistsByEmailAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task HandleAsync_EmptyName_ReturnsValidation()
    {
        _users.Setup(x => x.ExistsByEmailAsync("ok@example.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        _hasher.Setup(x => x.Hash("secret")).Returns("hash");

        var sut = CreateSut();
        var result = await sut.HandleAsync(new RegisterCommand
        {
            Email = "ok@example.com",
            Password = "secret",
            Name = "   "
        });

        result.IsSuccess.Should().BeFalse();
        result.Error!.Type.Should().Be(ErrorType.Validation);
        _users.Verify(x => x.SaveAsync(It.IsAny<DomainUser>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
