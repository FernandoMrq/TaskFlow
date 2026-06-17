using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Orleans;
using TaskManager.Domain;
using DomainTask = TaskManager.Domain.Aggregates.Tasks.Task;
using TaskManager.Infrastructure.Grains;

namespace TaskManager.Infrastructure.Tests.Grains;

public sealed class TaskGrainSyncTests
{
    [Fact]
    public async Task AfterTaskCommittedAsync_calls_InitializeAsync_when_task_exists()
    {
        var taskId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var domainTask = DomainTask.Create(userId, "synced", "body", null);
        typeof(DomainTask).GetProperty(nameof(DomainTask.Id))!
            .SetValue(domainTask, taskId);

        var repo = new Mock<ITaskRepository>();
        repo.Setup(r => r.GetByIdAsync(taskId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(domainTask);

        var grain = new Mock<ITaskGrain>();
        var factory = new Mock<IGrainFactory>();
        factory.Setup(f => f.GetGrain<ITaskGrain>(taskId, It.IsAny<string>()))
            .Returns(grain.Object);

        var sync = new TaskGrainSync(factory.Object, repo.Object, NullLogger<TaskGrainSync>.Instance);

        await sync.AfterTaskCommittedAsync(taskId, CancellationToken.None);

        grain.Verify(
            g => g.InitializeAsync(
                It.Is<TaskSnapshot>(s => s.Id == taskId && s.Title == "synced"),
                It.IsAny<CancellationToken>()),
            Times.Once);
        grain.Verify(g => g.DeleteAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task AfterTaskCommittedAsync_calls_DeleteAsync_when_task_missing()
    {
        var taskId = Guid.NewGuid();
        var repo = new Mock<ITaskRepository>();
        repo.Setup(r => r.GetByIdAsync(taskId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((DomainTask?)null);

        var grain = new Mock<ITaskGrain>();
        var factory = new Mock<IGrainFactory>();
        factory.Setup(f => f.GetGrain<ITaskGrain>(taskId, It.IsAny<string>()))
            .Returns(grain.Object);

        var sync = new TaskGrainSync(factory.Object, repo.Object, NullLogger<TaskGrainSync>.Instance);

        await sync.AfterTaskCommittedAsync(taskId, CancellationToken.None);

        grain.Verify(g => g.DeleteAsync(It.IsAny<CancellationToken>()), Times.Once);
        grain.Verify(g => g.InitializeAsync(It.IsAny<TaskSnapshot>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task AfterTaskCommittedAsync_is_idempotent_when_grain_initialize_succeeds_twice()
    {
        var taskId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var domainTask = DomainTask.Create(userId, "idempotent", null, null);
        typeof(DomainTask).GetProperty(nameof(DomainTask.Id))!
            .SetValue(domainTask, taskId);

        var repo = new Mock<ITaskRepository>();
        repo.Setup(r => r.GetByIdAsync(taskId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(domainTask);

        var grain = new Mock<ITaskGrain>();
        var factory = new Mock<IGrainFactory>();
        factory.Setup(f => f.GetGrain<ITaskGrain>(taskId, It.IsAny<string>()))
            .Returns(grain.Object);

        var sync = new TaskGrainSync(factory.Object, repo.Object, NullLogger<TaskGrainSync>.Instance);

        await sync.AfterTaskCommittedAsync(taskId, CancellationToken.None);
        await sync.AfterTaskCommittedAsync(taskId, CancellationToken.None);

        grain.Verify(
            g => g.InitializeAsync(It.IsAny<TaskSnapshot>(), It.IsAny<CancellationToken>()),
            Times.Exactly(2));
    }

    [Fact]
    public async Task AfterTaskCommittedAsync_retries_initialize_on_transient_failure_then_succeeds()
    {
        var taskId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var domainTask = DomainTask.Create(userId, "retry", null, null);
        typeof(DomainTask).GetProperty(nameof(DomainTask.Id))!
            .SetValue(domainTask, taskId);

        var repo = new Mock<ITaskRepository>();
        repo.Setup(r => r.GetByIdAsync(taskId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(domainTask);

        var grain = new Mock<ITaskGrain>();
        var callCount = 0;
        grain.Setup(g => g.InitializeAsync(It.IsAny<TaskSnapshot>(), It.IsAny<CancellationToken>()))
            .Returns(() =>
            {
                callCount++;
                if (callCount < 3)
                {
                    return Task.FromException(new InvalidOperationException("transient grain write"));
                }

                return Task.CompletedTask;
            });

        var factory = new Mock<IGrainFactory>();
        factory.Setup(f => f.GetGrain<ITaskGrain>(taskId, It.IsAny<string>()))
            .Returns(grain.Object);

        var sync = new TaskGrainSync(factory.Object, repo.Object, NullLogger<TaskGrainSync>.Instance);

        await sync.AfterTaskCommittedAsync(taskId, CancellationToken.None);

        grain.Verify(
            g => g.InitializeAsync(It.IsAny<TaskSnapshot>(), It.IsAny<CancellationToken>()),
            Times.Exactly(3));
    }

    [Fact]
    public async Task AfterTaskCommittedAsync_throws_after_max_attempts()
    {
        var taskId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var domainTask = DomainTask.Create(userId, "fail", null, null);
        typeof(DomainTask).GetProperty(nameof(DomainTask.Id))!
            .SetValue(domainTask, taskId);

        var repo = new Mock<ITaskRepository>();
        repo.Setup(r => r.GetByIdAsync(taskId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(domainTask);

        var grain = new Mock<ITaskGrain>();
        grain.Setup(g => g.InitializeAsync(It.IsAny<TaskSnapshot>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("persistent failure"));

        var factory = new Mock<IGrainFactory>();
        factory.Setup(f => f.GetGrain<ITaskGrain>(taskId, It.IsAny<string>()))
            .Returns(grain.Object);

        var sync = new TaskGrainSync(factory.Object, repo.Object, NullLogger<TaskGrainSync>.Instance);

        var act = async () => await sync.AfterTaskCommittedAsync(taskId, CancellationToken.None);

        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("persistent failure");
        grain.Verify(
            g => g.InitializeAsync(It.IsAny<TaskSnapshot>(), It.IsAny<CancellationToken>()),
            Times.Exactly(3));
    }
}
