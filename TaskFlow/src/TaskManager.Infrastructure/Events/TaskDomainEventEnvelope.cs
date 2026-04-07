using Orleans;

namespace TaskManager.Infrastructure.Events;

[GenerateSerializer]
public sealed class TaskDomainEventEnvelope
{
    [Id(0)] public string EventType { get; set; } = "";

    [Id(1)] public Guid TaskId { get; set; }

    [Id(2)] public Guid UserId { get; set; }

    [Id(3)] public string PayloadJson { get; set; } = "";

    [Id(4)] public long OccurredOnUnixMilliseconds { get; set; }
}
