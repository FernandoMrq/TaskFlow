// Integration tests against a real SQL Server instance (Testcontainers).
// Validates actual database behavior (SqlClient, migration scripts, soft-delete reads) alongside
// fast Moq/fake-based tests in Application and API layers.

using System.Text;
using System.Text.Json;
using DotNet.Testcontainers.Images;
using FluentAssertions;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using TaskManager.Domain.Aggregates.Users;
using TaskManager.Infrastructure.Persistence;
using Testcontainers.MsSql;
using DomainTask = TaskManager.Domain.Aggregates.Tasks.Task;

namespace TaskManager.Infrastructure.Tests.Persistence;

/// <summary>
/// Smoke tests that <strong>spin up a real SQL Server</strong> (Docker container via Testcontainers.MsSql)
/// to validate actual persistence behavior — they do not replace unit tests that use mocks.
/// </summary>
/// <remarks>
/// <para>
/// Each run starts the container, runs <see cref="SqlServerDatabaseMigrator"/> (same embedded scripts as the app),
/// and exercises <see cref="SqlUserRepository"/> / <see cref="SqlTaskRepository"/> against the real engine.
/// </para>
/// <para>
/// Requires Docker available to the test process. The project uses a hybrid strategy: most tests mock repository
/// interfaces or use in-memory fakes; this class targets SQL, types, and database semantics that mocks cannot reproduce.
/// </para>
/// </remarks>
public sealed class SqlRepositoriesSmokeTests
{
    /// <summary>
    /// After migrations, verifies user and task round-trip persistence against SQL Server.
    /// </summary>
    [Fact]
    public async Task Save_user_and_task_then_round_trip_by_id()
    {
        await using var container = new MsSqlBuilder()
            .WithImage("mcr.microsoft.com/mssql/server:2022-latest")
            .WithImagePullPolicy(PullPolicy.Missing)
            .Build();
        await container.StartAsync();

        var builder = new SqlConnectionStringBuilder(container.GetConnectionString())
        {
            InitialCatalog = "TaskFlow"
        };
        var connectionString = builder.ConnectionString;
        var json = JsonSerializer.Serialize(new Dictionary<string, object>
        {
            ["ConnectionStrings"] = new Dictionary<string, string> { ["SqlServer"] = connectionString }
        });
        await using var stream = new MemoryStream(Encoding.UTF8.GetBytes(json));
        var configuration = new ConfigurationBuilder()
            .AddJsonStream(stream)
            .Build();

        var migrator = new SqlServerDatabaseMigrator(configuration, NullLogger<SqlServerDatabaseMigrator>.Instance);
        await migrator.MigrateAsync();

        var factory = new SqlConnectionFactory(configuration);
        var userRepo = new SqlUserRepository(factory);
        var taskRepo = new SqlTaskRepository(factory);

        var user = User.Create($"smoke-{Guid.NewGuid():N}@example.com", "Smoke User", "fake-hash-for-smoke-test");
        await userRepo.SaveAsync(user);

        var task = DomainTask.Create(user.Id, "Smoke task", null, null);
        await taskRepo.SaveAsync(task);

        var loadedUser = await userRepo.GetByIdAsync(user.Id);
        var loadedTask = await taskRepo.GetByIdAsync(task.Id);

        loadedUser.Should().NotBeNull();
        loadedUser!.Email.Value.Should().Be(user.Email.Value);
        loadedTask.Should().NotBeNull();
        loadedTask!.Title.Value.Should().Be("Smoke task");
        loadedTask.UserId.Should().Be(user.Id);
    }
}
