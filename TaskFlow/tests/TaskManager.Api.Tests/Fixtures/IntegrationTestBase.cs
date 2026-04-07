using Microsoft.AspNetCore.Mvc.Testing;

namespace TaskManager.Api.Tests.Fixtures;

public abstract class IntegrationTestBase : IClassFixture<TaskFlowWebApplicationFactory>
{
    protected IntegrationTestBase(TaskFlowWebApplicationFactory factory)
    {
        Factory = factory;
    }

    protected TaskFlowWebApplicationFactory Factory { get; }

    protected HttpClient CreateClient() => Factory.CreateClient();
}
