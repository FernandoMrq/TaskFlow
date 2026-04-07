using Microsoft.Data.SqlClient;

namespace TaskManager.Infrastructure.Persistence;

public interface IDbConnectionFactory
{
    /// <summary>Opens a connection to the configured application database (TaskFlow).</summary>
    Task<SqlConnection> CreateOpenConnectionAsync(CancellationToken cancellationToken = default);
}
