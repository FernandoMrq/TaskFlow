using FluentAssertions;
using Moq;
using TaskManager.Application.Common;
using TaskManager.Application.Tasks.Delete;
using TaskManager.Domain;
using DomainTask = TaskManager.Domain.Aggregates.Tasks.Task;
using DomainTaskStatus = TaskManager.Domain.ValueObjects.TaskStatus;

namespace TaskManager.Application.Tests.Tasks;

public sealed class DeleteTaskHandlerTests
{
    private readonly Mock<ITaskRepository> _tasks = new();
    private readonly Mock<IDomainEventDispatcher> _dispatcher = new();

    private DeleteTaskHandler CreateSut() => new(_tasks.Object, _dispatcher.Object);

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
        var result = await sut.HandleAsync(new DeleteTaskCommand { TaskId = taskId, UserId = userId });

        result.IsSuccess.Should().BeFalse();
        result.Error!.Type.Should().Be(ErrorType.DomainRule);
        _tasks.Verify(x => x.DeleteAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
