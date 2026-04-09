using System.Text.Json;
using Orleans;
using Orleans.Streams;
using TaskManager.Domain;

namespace TaskManager.Infrastructure.Events;

/// <summary>
/// Publishes domain events to Orleans streams (per-user stream id) so grains and other subscribers can react asynchronously.
/// </summary>
/// <remarks>
/// Registered with <see cref="CompositeDomainEventDispatcher"/> alongside <see cref="IEventLogRepository"/> (SQL append before stream publish).
/// </remarks>
public sealed class OrleansStreamDomainEventDispatcher : ITaskEventStreamPublisher
{
    public const string StreamProviderName = "TaskEventStream";

    public const string StreamNamespace = "task-events";

    private readonly IClusterClient _clusterClient;

    public OrleansStreamDomainEventDispatcher(IClusterClient clusterClient)
    {
        _clusterClient = clusterClient;
    }

    public async Task PublishAsync(DomainEvent domainEvent, CancellationToken cancellationToken = default)
    {
        var userId = GetUserId(domainEvent);
        var payload = JsonSerializer.Serialize(domainEvent, domainEvent.GetType());
        var envelope = new TaskDomainEventEnvelope
        {
            EventType = domainEvent.GetType().Name,
            TaskId = GetTaskId(domainEvent),
            UserId = userId,
            PayloadJson = payload,
            OccurredOnUnixMilliseconds = domainEvent.OccurredOn.ToUnixTimeMilliseconds()
        };

        var streamProvider = _clusterClient.GetStreamProvider(StreamProviderName);
        var stream = streamProvider.GetStream<TaskDomainEventEnvelope>(
            StreamId.Create(StreamNamespace, userId.ToString("N")));
        await stream.OnNextAsync(envelope).ConfigureAwait(false);
    }

    private static Guid GetUserId(DomainEvent e) => e switch
    {
        TaskCreatedEvent t => t.UserId,
        TaskUpdatedEvent t => t.UserId,
        TaskStatusChangedEvent t => t.UserId,
        TaskDeletedEvent t => t.UserId,
        _ => Guid.Empty
    };

    private static Guid GetTaskId(DomainEvent e) => e switch
    {
        TaskCreatedEvent t => t.TaskId,
        TaskUpdatedEvent t => t.TaskId,
        TaskStatusChangedEvent t => t.TaskId,
        TaskDeletedEvent t => t.TaskId,
        _ => Guid.Empty
    };
}
