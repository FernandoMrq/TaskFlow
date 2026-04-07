using Orleans;

namespace TaskManager.Infrastructure.Grains;

[GenerateSerializer]
public sealed class UserSessionGrainState
{
    [Id(0)] public List<Guid> TaskIds { get; set; } = new();
}
