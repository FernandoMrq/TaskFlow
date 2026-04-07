using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Orleans.Serialization;
using TaskManager.Infrastructure.Events;
using TaskManager.Infrastructure.Grains;

namespace TaskManager.Infrastructure.Tests;

/// <summary>
/// Verifies codegen serializers under Orleans 10 for stream payloads and grain state (no silent wire-format drift).
/// </summary>
public sealed class OrleansSerializationTests
{
    private static T RoundTrip<T>(T value) where T : notnull
    {
        var services = new ServiceCollection();
        services.AddSerializer(static builder => builder.AddAssembly(typeof(TaskDomainEventEnvelope).Assembly));
        using var provider = services.BuildServiceProvider();
        var serializer = provider.GetRequiredService<Serializer>();
        return serializer.Deserialize<T>(serializer.SerializeToArray(value));
    }

    [Fact]
    public void TaskDomainEventEnvelope_round_trips_through_Orleans_serializer()
    {
        var original = new TaskDomainEventEnvelope
        {
            EventType = "TaskCreatedEvent",
            TaskId = Guid.Parse("a1b2c3d4-e5f6-4a5b-8c9d-0e1f2a3b4c5d"),
            UserId = Guid.Parse("b2c3d4e5-f6a7-5b6c-9d0e-1f2a3b4c5d6e"),
            PayloadJson = """{"taskId":"a1b2c3d4-e5f6-4a5b-8c9d-0e1f2a3b4c5d"}""",
            OccurredOnUnixMilliseconds = 1_700_000_000_000L
        };

        var copy = RoundTrip(original);

        copy.Should().NotBeSameAs(original);
        copy.EventType.Should().Be(original.EventType);
        copy.TaskId.Should().Be(original.TaskId);
        copy.UserId.Should().Be(original.UserId);
        copy.PayloadJson.Should().Be(original.PayloadJson);
        copy.OccurredOnUnixMilliseconds.Should().Be(original.OccurredOnUnixMilliseconds);
    }

    [Fact]
    public void UserSessionGrainState_round_trips_through_Orleans_serializer()
    {
        var original = new UserSessionGrainState { TaskIds = [Guid.NewGuid(), Guid.NewGuid()] };
        var copy = RoundTrip(original);
        copy.TaskIds.Should().Equal(original.TaskIds);
    }
}
