using FluentAssertions;
using Moq;
using TaskManager.Domain;
using TaskManager.Infrastructure.Events;

namespace TaskManager.Infrastructure.Tests.Events;

public sealed class CompositeDomainEventDispatcherTests
{
    /// <summary>
    /// Task lifecycle events must append to <see cref="IEventLogRepository"/> in the same dispatch path as stream publish.
    /// </summary>
    [Fact]
    public async Task DispatchAsync_TaskCreatedEvent_appends_to_event_log_then_publishes_stream()
    {
        var taskId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var userId = Guid.Parse("22222222-2222-2222-2222-222222222222");
        var occurred = DateTimeOffset.Parse("2026-04-08T12:00:00Z");
        var domainEvent = new TaskCreatedEvent(taskId, userId, "Title", occurred);

        var captured = new List<TaskEventLogEntry>();
        var eventLog = new Mock<IEventLogRepository>();
        eventLog
            .Setup(x => x.AppendAsync(It.IsAny<TaskEventLogEntry>(), It.IsAny<CancellationToken>()))
            .Callback<TaskEventLogEntry, CancellationToken>((e, _) => captured.Add(e))
            .Returns(Task.CompletedTask);

        var streams = new Mock<ITaskEventStreamPublisher>();
        streams
            .Setup(x => x.PublishAsync(domainEvent, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var sql = new SqlDomainEventDispatcher(new Mock<IEventLogRepository>().Object);
        var sut = new CompositeDomainEventDispatcher(sql, streams.Object, eventLog.Object);

        await sut.DispatchAsync(domainEvent);

        captured.Should().ContainSingle();
        var entry = captured[0];
        entry.TaskId.Should().Be(taskId);
        entry.UserId.Should().Be(userId);
        entry.EventType.Should().Be(nameof(TaskCreatedEvent));
        entry.OccurredAt.Should().Be(occurred);
        entry.PayloadJson.Should().Contain(taskId.ToString("D"), Exactly.Once());
        entry.PayloadJson.Should().Contain("Title");

        streams.Verify(x => x.PublishAsync(domainEvent, It.IsAny<CancellationToken>()), Times.Once);
        eventLog.Verify(x => x.AppendAsync(It.IsAny<TaskEventLogEntry>(), It.IsAny<CancellationToken>()), Times.Once);
    }
}
