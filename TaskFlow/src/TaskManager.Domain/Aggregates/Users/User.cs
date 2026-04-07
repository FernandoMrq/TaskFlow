using TaskManager.Domain;
using TaskManager.Domain.ValueObjects;

namespace TaskManager.Domain.Aggregates.Users;

public sealed class User : AggregateRoot
{
    public Guid Id { get; private set; }
    public Email Email { get; private set; } = null!;
    public string Name { get; private set; } = null!;
    public string PasswordHash { get; private set; } = null!;

    private User()
    {
    }

    public static User Create(string email, string name, string passwordHash)
    {
        var emailVo = Email.Create(email);
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("Name is required.");
        }

        if (string.IsNullOrWhiteSpace(passwordHash))
        {
            throw new DomainException("Password hash is required.");
        }

        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = emailVo,
            Name = name.Trim(),
            PasswordHash = passwordHash
        };

        user.RaiseDomainEvent(new UserCreatedEvent(user.Id, user.Email.Value, DateTimeOffset.UtcNow));
        return user;
    }

    /// <summary>Rehydrates a user from persistence (e.g. SQL).</summary>
    public static User Reconstitute(Guid id, string email, string name, string passwordHash)
    {
        return new User
        {
            Id = id,
            Email = Email.Create(email),
            Name = name,
            PasswordHash = passwordHash
        };
    }
}
