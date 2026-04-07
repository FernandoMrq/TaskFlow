using FluentAssertions;
using Moq;
using TaskManager.Application.Common;
using TaskManager.Application.Interfaces;
using TaskManager.Application.Tasks.Create;
using TaskManager.Domain;
using DomainTask = TaskManager.Domain.Aggregates.Tasks.Task;
using DomainTaskStatus = TaskManager.Domain.ValueObjects.TaskStatus;

namespace TaskManager.Application.Tests.Tasks;

public sealed class CreateTaskHandlerTests
{
    private readonly Mock<ITaskRepository> _tasks = new();
    private readonly Mock<IDomainEventDispatcher> _dispatcher = new();
    private readonly Mock<ITaskGrainSync> _grainSync = new();

    private CreateTaskHandler CreateSut() => new(_tasks.Object, _dispatcher.Object, _grainSync.Object);

    [Fact]
    public async Task HandleAsync_ValidCommand_ReturnsOkAndDispatchesTaskCreatedEvent()
    {
        var userId = Guid.NewGuid();
        var sut = CreateSut();

        var result = await sut.HandleAsync(new CreateTaskCommand
        {
            UserId = userId,
            Title = "Hello",
            Description = null,
            DueDate = null
        });

        result.IsSuccess.Should().BeTrue();
        result.Value!.Title.Should().Be("Hello");
        result.Value.Status.Should().Be(DomainTaskStatus.Todo.Value);

        _tasks.Verify(x => x.SaveAsync(It.IsAny<DomainTask>(), It.IsAny<CancellationToken>()), Times.Once);
        _dispatcher.Verify(
            x => x.DispatchAsync(It.IsAny<TaskCreatedEvent>(), It.IsAny<CancellationToken>()),
            Times.Once);
        _grainSync.Verify(
            x => x.AfterTaskCommittedAsync(result.Value!.Id, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task HandleAsync_InvalidTitle_ReturnsDomainRule()
    {
        var sut = CreateSut();

        var result = await sut.HandleAsync(new CreateTaskCommand
        {
            UserId = Guid.NewGuid(),
            Title = "",
            Description = null,
            DueDate = null
        });

        result.IsSuccess.Should().BeFalse();
        result.Error!.Type.Should().Be(ErrorType.DomainRule);
        _tasks.Verify(x => x.SaveAsync(It.IsAny<DomainTask>(), It.IsAny<CancellationToken>()), Times.Never);
        _grainSync.Verify(x => x.AfterTaskCommittedAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task HandleAsync_PastDueDate_ReturnsDomainRule()
    {
        var past = DateTime.UtcNow.Date.AddDays(-3);
        var sut = CreateSut();

        var result = await sut.HandleAsync(new CreateTaskCommand
        {
            UserId = Guid.NewGuid(),
            Title = "Ok",
            Description = null,
            DueDate = past
        });

        result.IsSuccess.Should().BeFalse();
        result.Error!.Type.Should().Be(ErrorType.DomainRule);
        _grainSync.Verify(x => x.AfterTaskCommittedAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
