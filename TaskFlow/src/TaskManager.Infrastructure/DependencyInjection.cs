using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TaskManager.Application.Interfaces;
using TaskManager.Domain;
using TaskManager.Infrastructure.Events;
using TaskManager.Infrastructure.Grains;
using TaskManager.Infrastructure.Persistence;
using TaskManager.Infrastructure.Security;

namespace TaskManager.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddTaskFlowInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));
        services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();
        services.AddSingleton<IJwtProvider, JwtProvider>();
        services.AddSingleton<ITaskGrainSync, NoOpTaskGrainSync>();
        services.AddScoped<IDomainEventDispatcher, SqlDomainEventDispatcher>();
        services.AddScoped<IUserRepository, SqlUserRepository>();
        services.AddScoped<ITaskRepository, SqlTaskRepository>();
        services.AddSingleton<IDbConnectionFactory, SqlConnectionFactory>();
        services.AddSingleton<SqlServerDatabaseMigrator>();
        return services;
    }
}
