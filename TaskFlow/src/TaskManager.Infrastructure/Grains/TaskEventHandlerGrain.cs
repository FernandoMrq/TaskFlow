using Orleans;
using Orleans.Streams;
using TaskManager.Domain;
using TaskManager.Infrastructure.Events;

namespace TaskManager.Infrastructure.Grains;

[ImplicitStreamSubscription(
    OrleansStreamDomainEventDispatcher.StreamProviderName,
    OrleansStreamDomainEventDispatcher.StreamNamespace)]
public sealed class TaskEventHandlerGrain : Grain, IAsyncObserver<TaskDomainEventEnvelope>
{
    private readonly IEventLogRepository _eventLog;

    public TaskEventHandlerGrain(IEventLogRepository eventLog)
    {
        _eventLog = eventLog;
    }

    public Task OnNextAsync(TaskDomainEventEnvelope item, StreamSequenceToken? token = null)
    {
        var occurredAt = DateTimeOffset.FromUnixTimeMilliseconds(item.OccurredOnUnixMilliseconds);
        var entry = new TaskEventLogEntry(
            item.TaskId,
            item.UserId,
            item.EventType,
            item.PayloadJson,
            occurredAt);
        return _eventLog.AppendAsync(entry);
    }

    public Task OnErrorAsync(Exception ex) => Task.CompletedTask;

    public Task OnCompletedAsync() => Task.CompletedTask;
}
