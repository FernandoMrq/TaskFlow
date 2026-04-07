using TaskManager.Domain;

namespace TaskManager.Api.Tests.Fixtures;

public sealed class NoOpDomainEventDispatcher : IDomainEventDispatcher
{
    public Task DispatchAsync(DomainEvent domainEvent, CancellationToken cancellationToken = default) =>
        Task.CompletedTask;
}
