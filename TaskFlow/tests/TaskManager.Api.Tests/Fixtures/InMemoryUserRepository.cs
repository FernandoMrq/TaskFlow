using System.Collections.Concurrent;
using TaskManager.Domain;
using TaskManager.Domain.Aggregates.Users;

namespace TaskManager.Api.Tests.Fixtures;

public sealed class InMemoryUserRepository : IUserRepository
{
    private readonly ConcurrentDictionary<string, User> _byEmail = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<Guid, User> _byId = new();

    public Task<bool> ExistsByEmailAsync(string email, CancellationToken cancellationToken = default) =>
        Task.FromResult(_byEmail.ContainsKey(email));

    public Task SaveAsync(User user, CancellationToken cancellationToken = default)
    {
        _byEmail[user.Email.Value] = user;
        _byId[user.Id] = user;
        return Task.CompletedTask;
    }

    public Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        _byEmail.TryGetValue(email, out var user);
        return Task.FromResult(user);
    }

    public Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        _byId.TryGetValue(id, out var user);
        return Task.FromResult(user);
    }
}
