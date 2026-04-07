using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using TaskManager.Domain;

namespace TaskManager.Api.Tests.Fixtures;

/// <summary>Test host uses <c>Testing</c> environment: in-memory Orleans, no SQL migrations.</summary>
public sealed class TaskFlowWebApplicationFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureTestServices(services =>
        {
            services.AddSingleton<IUserRepository, InMemoryUserRepository>();
            services.AddSingleton<ITaskRepository, InMemoryTaskRepository>();
            services.AddSingleton<IDomainEventDispatcher, NoOpDomainEventDispatcher>();
        });
    }
}
