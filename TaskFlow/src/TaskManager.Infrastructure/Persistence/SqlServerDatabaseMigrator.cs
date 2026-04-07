using System.Reflection;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace TaskManager.Infrastructure.Persistence;

/// <summary>Runs versioned embedded SQL scripts: database bootstrap, app tables, Orleans ADO.NET schema (incl. clustering migrations).</summary>
public sealed class SqlServerDatabaseMigrator
{
    private const string ResourcePrefix = "TaskManager.Infrastructure.Persistence.Scripts.";
    private const string MasterCatalog = "master";
    private const string AppCatalog = "TaskFlow";

    private readonly IConfiguration _configuration;
    private readonly ILogger<SqlServerDatabaseMigrator> _logger;

    public SqlServerDatabaseMigrator(IConfiguration configuration, ILogger<SqlServerDatabaseMigrator> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    public async Task MigrateAsync(CancellationToken cancellationToken = default)
    {
        var baseConnectionString = _configuration.GetConnectionString("SqlServer")
            ?? throw new InvalidOperationException("ConnectionStrings:SqlServer is required.");

        var masterConnectionString = WithDatabase(baseConnectionString, MasterCatalog);
        var appConnectionString = WithDatabase(baseConnectionString, AppCatalog);

        var assembly = typeof(SqlServerDatabaseMigrator).Assembly;
        var scriptNames = assembly.GetManifestResourceNames()
            .Where(static n => n.StartsWith(ResourcePrefix, StringComparison.Ordinal)
                && n.EndsWith(".sql", StringComparison.OrdinalIgnoreCase))
            .OrderBy(static n => n, StringComparer.Ordinal)
            .ToList();

        var bootstrapName = ResourcePrefix + "000_CreateDatabase_TaskFlow.sql";
        if (scriptNames.Contains(bootstrapName))
        {
            var sql = await ReadScriptAsync(assembly, bootstrapName, cancellationToken).ConfigureAwait(false);
            await ExecuteNonQueryAsync(masterConnectionString, sql, bootstrapName, cancellationToken)
                .ConfigureAwait(false);
        }

        foreach (var name in scriptNames)
        {
            if (string.Equals(name, bootstrapName, StringComparison.Ordinal))
                continue;

            var sql = await ReadScriptAsync(assembly, name, cancellationToken).ConfigureAwait(false);
            await ExecuteNonQueryAsync(appConnectionString, sql, name, cancellationToken).ConfigureAwait(false);
        }
    }

    private static string WithDatabase(string connectionString, string database)
    {
        var builder = new SqlConnectionStringBuilder(connectionString)
        {
            InitialCatalog = database
        };
        return builder.ConnectionString;
    }

    private static async Task<string> ReadScriptAsync(Assembly assembly, string name, CancellationToken ct)
    {
        await using var stream = assembly.GetManifestResourceStream(name)
            ?? throw new InvalidOperationException($"Missing embedded script: {name}");
        using var reader = new StreamReader(stream);
        return await reader.ReadToEndAsync(ct).ConfigureAwait(false);
    }

    private async Task ExecuteNonQueryAsync(
        string connectionString,
        string sql,
        string scriptName,
        CancellationToken cancellationToken)
    {
        _logger.LogInformation("Applying SQL migration {Script}", scriptName);

        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.CommandTimeout = 300;
        await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }
}
