using FluentAssertions;
using TaskManager.Application;

namespace TaskManager.Application.Tests;

public sealed class PlaceholderTests
{
    [Fact]
    public void Application_assembly_loads()
    {
        typeof(ApplicationAssemblyMarker).Assembly.FullName.Should().NotBeNullOrEmpty();
    }
}
