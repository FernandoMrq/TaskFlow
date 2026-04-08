using Microsoft.Data.SqlClient;
using TaskManager.Domain;
using TaskManager.Domain.Aggregates.Users;

namespace TaskManager.Infrastructure.Persistence;

/// <summary>
/// <see cref="IUserRepository"/> implementation using Microsoft.Data.SqlClient with parameterized queries only.
/// </summary>
public sealed class SqlUserRepository : IUserRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public SqlUserRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<bool> ExistsByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT 1 FROM users WHERE email = @email;";
        command.Parameters.AddWithValue("@email", email);
        var result = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        return result is not null;
    }

    public async Task SaveAsync(User user, CancellationToken cancellationToken = default)
    {
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO users (id, name, email, password_hash, created_at, updated_at)
            VALUES (@id, @name, @email, @password_hash, SYSDATETIMEOFFSET(), SYSDATETIMEOFFSET());
            """;
        command.Parameters.AddWithValue("@id", user.Id);
        command.Parameters.AddWithValue("@name", user.Name);
        command.Parameters.AddWithValue("@email", user.Email.Value);
        command.Parameters.AddWithValue("@password_hash", user.PasswordHash);
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT id, name, email, password_hash
            FROM users
            WHERE email = @email;
            """;
        command.Parameters.AddWithValue("@email", email);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            return null;
        }

        return Map(reader);
    }

    public async Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await using var connection = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT id, name, email, password_hash
            FROM users
            WHERE id = @id;
            """;
        command.Parameters.AddWithValue("@id", id);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            return null;
        }

        return Map(reader);
    }

    private static User Map(SqlDataReader reader)
    {
        var id = reader.GetGuid(0);
        var name = reader.GetString(1);
        var email = reader.GetString(2);
        var passwordHash = reader.GetString(3);
        return User.Reconstitute(id, email, name, passwordHash);
    }
}
