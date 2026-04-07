using FluentAssertions;
using TaskManager.Domain;

namespace TaskManager.Domain.Tests;

public sealed class PlaceholderTests
{
    [Fact]
    public void Domain_assembly_loads()
    {
        typeof(DomainAssemblyMarker).Assembly.FullName.Should().NotBeNullOrEmpty();
    }
}
