using System.Net;
using System.Text.Json;
using FluentAssertions;
using TaskManager.Api.Tests.Fixtures;

namespace TaskManager.Api.Tests;

public sealed class PublicApiTests(TaskFlowWebApplicationFactory factory) : IntegrationTestBase(factory)
{
    [Fact]
    public async Task Get_status_returns_healthy_payload()
    {
        var response = await CreateClient().GetAsync(new Uri("/api/public/status", UriKind.Relative));
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var json = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(json);
        doc.RootElement.GetProperty("status").GetString().Should().Be("healthy");
        var ts = doc.RootElement.GetProperty("timestamp").GetString();
        DateTimeOffset.TryParse(ts, out var parsed).Should().BeTrue();
        parsed.Should().NotBe(default);
    }

    [Fact]
    public async Task Get_version_returns_semver_string()
    {
        var response = await CreateClient().GetAsync(new Uri("/api/public/version", UriKind.Relative));
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var json = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(json);
        doc.RootElement.GetProperty("version").GetString().Should().Be("1.0.0");
    }
}
