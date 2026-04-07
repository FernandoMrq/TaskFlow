using FluentAssertions;
using Moq;
using TaskManager.Application.Common;
using TaskManager.Application.Interfaces;
using TaskManager.Application.Tasks.Update;
using TaskManager.Domain;
using DomainTask = TaskManager.Domain.Aggregates.Tasks.Task;
using DomainTaskStatus = TaskManager.Domain.ValueObjects.TaskStatus;

namespace TaskManager.Application.Tests.Tasks;

public sealed class UpdateTaskHandlerTests
{
    private readonly Mock<ITaskRepository> _tasks = new();
    private readonly Mock<IDomainEventDispatcher> _dispatcher = new();
    private readonly Mock<ITaskGrainSync> _grainSync = new();

    private UpdateTaskHandler CreateSut() => new(_tasks.Object, _dispatcher.Object, _grainSync.Object);

    [Fact]
    public async Task HandleAsync_TaskDone_ReturnsDomainRule()
    {
        var userId = Guid.NewGuid();
        var taskId = Guid.NewGuid();
        var task = DomainTask.Reconstitute(
            taskId,
            userId,
            "t",
            null,
            DomainTaskStatus.Done.Value,
            null,
            DateTime.UtcNow,
            DateTime.UtcNow);

        _tasks.Setup(x => x.GetByIdAsync(taskId, It.IsAny<CancellationToken>())).ReturnsAsync(task);

        var sut = CreateSut();
        var result = await sut.HandleAsync(new UpdateTaskCommand
        {
            TaskId = taskId,
            UserId = userId,
            Title = "new",
            Description = null,
            DueDate = null
        });

        result.IsSuccess.Should().BeFalse();
        result.Error!.Type.Should().Be(ErrorType.DomainRule);
        _tasks.Verify(x => x.UpdateAsync(It.IsAny<DomainTask>(), It.IsAny<CancellationToken>()), Times.Never);
        _grainSync.Verify(x => x.AfterTaskCommittedAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task HandleAsync_MissingTask_ReturnsNotFound()
    {
        var taskId = Guid.NewGuid();
        _tasks.Setup(x => x.GetByIdAsync(taskId, It.IsAny<CancellationToken>())).ReturnsAsync((DomainTask?)null);

        var sut = CreateSut();
        var result = await sut.HandleAsync(new UpdateTaskCommand
        {
            TaskId = taskId,
            UserId = Guid.NewGuid(),
            Title = "x",
            Description = null,
            DueDate = null
        });

        result.IsSuccess.Should().BeFalse();
        result.Error!.Type.Should().Be(ErrorType.NotFound);
        _grainSync.Verify(x => x.AfterTaskCommittedAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task HandleAsync_OtherUserTask_ReturnsNotFound()
    {
        var owner = Guid.NewGuid();
        var other = Guid.NewGuid();
        var taskId = Guid.NewGuid();
        var task = DomainTask.Reconstitute(
            taskId,
            owner,
            "t",
            null,
            DomainTaskStatus.Todo.Value,
            null,
            DateTime.UtcNow,
            DateTime.UtcNow);

        _tasks.Setup(x => x.GetByIdAsync(taskId, It.IsAny<CancellationToken>())).ReturnsAsync(task);

        var sut = CreateSut();
        var result = await sut.HandleAsync(new UpdateTaskCommand
        {
            TaskId = taskId,
            UserId = other,
            Title = "hijack",
            Description = null,
            DueDate = null
        });

        result.IsSuccess.Should().BeFalse();
        result.Error!.Type.Should().Be(ErrorType.NotFound);
        _tasks.Verify(x => x.UpdateAsync(It.IsAny<DomainTask>(), It.IsAny<CancellationToken>()), Times.Never);
        _grainSync.Verify(x => x.AfterTaskCommittedAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task HandleAsync_ValidUpdate_CallsGrainSyncAfterPersist()
    {
        var userId = Guid.NewGuid();
        var taskId = Guid.NewGuid();
        var task = DomainTask.Reconstitute(
            taskId,
            userId,
            "t",
            null,
            DomainTaskStatus.Todo.Value,
            null,
            DateTime.UtcNow,
            DateTime.UtcNow);

        _tasks.Setup(x => x.GetByIdAsync(taskId, It.IsAny<CancellationToken>())).ReturnsAsync(task);

        var sut = CreateSut();
        var result = await sut.HandleAsync(new UpdateTaskCommand
        {
            TaskId = taskId,
            UserId = userId,
            Title = "updated",
            Description = null,
            DueDate = null
        });

        result.IsSuccess.Should().BeTrue();
        _grainSync.Verify(x => x.AfterTaskCommittedAsync(taskId, It.IsAny<CancellationToken>()), Times.Once);
    }
}
