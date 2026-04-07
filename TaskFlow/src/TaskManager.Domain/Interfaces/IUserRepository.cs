using DomainUser = TaskManager.Domain.Aggregates.Users.User;

namespace TaskManager.Domain;

public interface IUserRepository
{
    Task<bool> ExistsByEmailAsync(string email, CancellationToken cancellationToken = default);

    Task SaveAsync(DomainUser user, CancellationToken cancellationToken = default);

    Task<DomainUser?> GetByEmailAsync(string email, CancellationToken cancellationToken = default);

    Task<DomainUser?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
}
