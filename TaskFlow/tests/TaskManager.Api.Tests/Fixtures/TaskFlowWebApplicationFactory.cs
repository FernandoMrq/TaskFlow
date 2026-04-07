using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace TaskManager.Api.Tests.Fixtures;

/// <summary>Test host uses <c>Testing</c> environment: in-memory Orleans, no SQL migrations.</summary>
public sealed class TaskFlowWebApplicationFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
    }
}
