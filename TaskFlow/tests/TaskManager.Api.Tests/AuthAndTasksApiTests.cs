using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using TaskManager.Api.Contracts;
using TaskManager.Application.Common;
using TaskManager.Application.DTOs;
using TaskManager.Api.Tests.Fixtures;

namespace TaskManager.Api.Tests;

public sealed class AuthAndTasksApiTests(TaskFlowWebApplicationFactory factory) : IntegrationTestBase(factory)
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    [Fact]
    public async Task Register_login_create_and_list_tasks_round_trip()
    {
        var email = $"{Guid.NewGuid():N}@test.local";
        var client = CreateClient();

        var registerResponse = await client.PostAsJsonAsync(
            new Uri("/api/auth/register", UriKind.Relative),
            new RegisterRequest
            {
                Email = email,
                Password = "sufficiently-long-password-1",
                Name = "Test User"
            });

        registerResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var auth = await registerResponse.Content.ReadFromJsonAsync<AuthResponse>(JsonOptions);
        auth.Should().NotBeNull();
        auth!.Token.Should().NotBeNullOrWhiteSpace();

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.Token);

        var tomorrow = DateTime.UtcNow.Date.AddDays(1);
        var createResponse = await client.PostAsJsonAsync(
            new Uri("/api/tasks", UriKind.Relative),
            new CreateTaskRequest
            {
                Title = "Integration task",
                Description = "from api tests",
                DueDate = tomorrow
            });

        createResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        var task = await createResponse.Content.ReadFromJsonAsync<TaskDto>(JsonOptions);
        task.Should().NotBeNull();
        task!.Title.Should().Be("Integration task");
        task.UserId.Should().Be(auth.UserId);

        var listResponse = await client.GetAsync(new Uri("/api/tasks?page=1&pageSize=10", UriKind.Relative));
        listResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var page = await listResponse.Content.ReadFromJsonAsync<PagedResult<TaskSummaryDto>>(JsonOptions);
        page.Should().NotBeNull();
        page!.Items.Should().ContainSingle(t => t.Id == task.Id);
    }

    [Fact]
    public async Task Create_task_with_past_due_date_returns_422_problem_details()
    {
        var email = $"{Guid.NewGuid():N}@test.local";
        var client = CreateClient();

        var registerResponse = await client.PostAsJsonAsync(
            new Uri("/api/auth/register", UriKind.Relative),
            new RegisterRequest
            {
                Email = email,
                Password = "sufficiently-long-password-1",
                Name = "Test User"
            });

        registerResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var auth = await registerResponse.Content.ReadFromJsonAsync<AuthResponse>(JsonOptions);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth!.Token);

        var past = DateTime.UtcNow.Date.AddDays(-2);
        var createResponse = await client.PostAsJsonAsync(
            new Uri("/api/tasks", UriKind.Relative),
            new CreateTaskRequest
            {
                Title = "Bad due",
                DueDate = past
            });

        createResponse.StatusCode.Should().Be((HttpStatusCode)422);
        var body = await createResponse.Content.ReadAsStringAsync();
        body.Should().Contain("detail");
    }
}
