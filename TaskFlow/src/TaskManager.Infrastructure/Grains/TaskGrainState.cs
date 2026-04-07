using Orleans;

namespace TaskManager.Infrastructure.Grains;

[GenerateSerializer]
public sealed class TaskGrainState
{
    [Id(0)] public Guid Id { get; set; }

    [Id(1)] public Guid UserId { get; set; }

    [Id(2)] public string Title { get; set; } = "";

    [Id(3)] public string? Description { get; set; }

    [Id(4)] public string Status { get; set; } = "";

    [Id(5)] public long? DueDateTicksUtc { get; set; }

    [Id(6)] public long CreatedAtTicksUtc { get; set; }

    [Id(7)] public long UpdatedAtTicksUtc { get; set; }

    [Id(8)] public bool IsDeleted { get; set; }
}
