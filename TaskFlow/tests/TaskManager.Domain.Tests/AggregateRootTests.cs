using FluentAssertions;

namespace TaskManager.Domain.Tests;

public sealed class AggregateRootTests
{
    [Fact]
    public void RaiseDomainEvent_adds_event_and_ClearDomainEvents_removes_them()
    {
        var aggregate = new SampleAggregate();
        var when = DateTimeOffset.UtcNow;

        aggregate.RaiseSample(when);

        aggregate.DomainEvents.Should().ContainSingle().Which.Should().BeOfType<SampleEvent>()
            .Which.OccurredOn.Should().Be(when);

        aggregate.ClearDomainEvents();

        aggregate.DomainEvents.Should().BeEmpty();
    }

    [Fact]
    public void RaiseDomainEvent_throws_when_event_is_null()
    {
        var aggregate = new SampleAggregate();

        var act = () => aggregate.RaiseNull();

        act.Should().Throw<ArgumentNullException>().WithParameterName("domainEvent");
    }

    [Fact]
    public void Domain_assembly_loads()
    {
        typeof(DomainAssemblyMarker).Assembly.FullName.Should().NotBeNullOrEmpty();
    }

    private sealed class SampleAggregate : AggregateRoot
    {
        public void RaiseSample(DateTimeOffset occurredOn) =>
            RaiseDomainEvent(new SampleEvent(occurredOn));

        public void RaiseNull() => RaiseDomainEvent(null!);
    }

    private sealed record SampleEvent(DateTimeOffset OccurredOn) : DomainEvent(OccurredOn);
}
