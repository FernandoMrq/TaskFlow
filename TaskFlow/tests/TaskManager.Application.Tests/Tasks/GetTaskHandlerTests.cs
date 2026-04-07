using FluentAssertions;
using Moq;
using TaskManager.Application.Common;
using TaskManager.Application.Tasks.GetById;
using TaskManager.Domain;
using DomainTask = TaskManager.Domain.Aggregates.Tasks.Task;
using DomainTaskStatus = TaskManager.Domain.ValueObjects.TaskStatus;

namespace TaskManager.Application.Tests.Tasks;

public sealed class GetTaskHandlerTests
{
    private readonly Mock<ITaskRepository> _tasks = new();

    private GetTaskHandler CreateSut() => new(_tasks.Object);

    [Fact]
    public async Task HandleAsync_MissingTask_ReturnsNotFound()
    {
        _tasks.Setup(x => x.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((DomainTask?)null);

        var sut = CreateSut();
        var result = await sut.HandleAsync(new GetTaskQuery { TaskId = Guid.NewGuid(), UserId = Guid.NewGuid() });

        result.IsSuccess.Should().BeFalse();
        result.Error!.Type.Should().Be(ErrorType.NotFound);
    }

    [Fact]
    public async Task HandleAsync_OtherUserTask_ReturnsNotFound()
    {
        var owner = Guid.NewGuid();
        var other = Guid.NewGuid();
        var task = DomainTask.Reconstitute(
            Guid.NewGuid(),
            owner,
            "t",
            null,
            DomainTaskStatus.Todo.Value,
            null,
            DateTime.UtcNow,
            DateTime.UtcNow);

        _tasks.Setup(x => x.GetByIdAsync(task.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(task);

        var sut = CreateSut();
        var result = await sut.HandleAsync(new GetTaskQuery { TaskId = task.Id, UserId = other });

        result.IsSuccess.Should().BeFalse();
        result.Error!.Type.Should().Be(ErrorType.NotFound);
    }
}
