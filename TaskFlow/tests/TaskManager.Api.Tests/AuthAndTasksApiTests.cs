using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using TaskManager.Api.Contracts;
using TaskManager.Application.Common;
using TaskManager.Application.DTOs;
using TaskManager.Api.Tests.Fixtures;

namespace TaskManager.Api.Tests;

/// <summary>
/// HTTP integration tests for auth registration/login and task endpoints (Problem Details on errors).
/// </summary>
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

        registerResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        AssertProblemMediaType(registerResponse, expectProblem: false);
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
        createResponse.Headers.Location.Should().NotBeNull();
        createResponse.Headers.Location!.ToString().Should().Contain("/api/tasks/");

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
        var client = await CreateAuthenticatedClientAsync(email);

        var past = DateTime.UtcNow.Date.AddDays(-2);
        var createResponse = await client.PostAsJsonAsync(
            new Uri("/api/tasks", UriKind.Relative),
            new CreateTaskRequest
            {
                Title = "Bad due",
                DueDate = past
            });

        await AssertProblemAsync(createResponse, HttpStatusCode.UnprocessableEntity);
        var body = await createResponse.Content.ReadAsStringAsync();
        body.Should().Contain("detail");
    }

    [Fact]
    public async Task Create_task_with_title_over_domain_max_returns_422_problem_details()
    {
        var email = $"{Guid.NewGuid():N}@test.local";
        var client = await CreateAuthenticatedClientAsync(email);
        var longTitle = new string('a', 201);

        var createResponse = await client.PostAsJsonAsync(
            new Uri("/api/tasks", UriKind.Relative),
            new CreateTaskRequest
            {
                Title = longTitle,
            });

        await AssertProblemAsync(createResponse, HttpStatusCode.UnprocessableEntity);
    }

    [Fact]
    public async Task Unauthorized_access_to_tasks_returns_401_problem_details()
    {
        var client = Factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        client.DefaultRequestHeaders.Clear();
        var response = await client.GetAsync(new Uri("/api/tasks", UriKind.Relative));
        await AssertProblemAsync(response, HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Invalid_status_filter_returns_400_problem_details()
    {
        var client = await CreateAuthenticatedClientAsync($"{Guid.NewGuid():N}@test.local");
        var response = await client.GetAsync(new Uri("/api/tasks?status=NotAStatus", UriKind.Relative));
        await AssertProblemAsync(response, HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Duplicate_register_returns_409_problem_details()
    {
        var email = $"{Guid.NewGuid():N}@test.local";
        var body = new RegisterRequest
        {
            Email = email,
            Password = "sufficiently-long-password-1",
            Name = "First"
        };

        var client = CreateClient();
        (await client.PostAsJsonAsync(new Uri("/api/auth/register", UriKind.Relative), body))
            .StatusCode.Should().Be(HttpStatusCode.Created);

        var conflict = await client.PostAsJsonAsync(new Uri("/api/auth/register", UriKind.Relative), body);
        await AssertProblemAsync(conflict, HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Login_with_wrong_password_returns_401_problem_details()
    {
        var email = $"{Guid.NewGuid():N}@test.local";
        var client = CreateClient();
        await client.PostAsJsonAsync(
            new Uri("/api/auth/register", UriKind.Relative),
            new RegisterRequest
            {
                Email = email,
                Password = "sufficiently-long-password-1",
                Name = "U"
            });

        var login = await client.PostAsJsonAsync(
            new Uri("/api/auth/login", UriKind.Relative),
            new LoginRequest { Email = email, Password = "wrong-password-xxxxxxxx" });

        await AssertProblemAsync(login, HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Cross_user_task_access_returns_404_problem_details()
    {
        var taskId = await CreateTaskAsUserAsync($"{Guid.NewGuid():N}a@test.local", "Secret task");
        var otherClient = await CreateAuthenticatedClientAsync($"{Guid.NewGuid():N}b@test.local");

        var get = await otherClient.GetAsync(new Uri($"/api/tasks/{taskId}", UriKind.Relative));
        await AssertProblemAsync(get, HttpStatusCode.NotFound);

        var patch = await otherClient.PatchAsJsonAsync(
            new Uri($"/api/tasks/{taskId}/status", UriKind.Relative),
            new ChangeTaskStatusRequest { NewStatus = "InProgress" });
        await AssertProblemAsync(patch, HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Invalid_status_transition_returns_422_with_domain_detail()
    {
        var client = await CreateAuthenticatedClientAsync($"{Guid.NewGuid():N}@test.local");
        var tomorrow = DateTime.UtcNow.Date.AddDays(1);
        var created = await client.PostAsJsonAsync(
            new Uri("/api/tasks", UriKind.Relative),
            new CreateTaskRequest { Title = "T", DueDate = tomorrow });
        var task = await created.Content.ReadFromJsonAsync<TaskDto>(JsonOptions);
        task.Should().NotBeNull();

        var badTransition = await client.PatchAsJsonAsync(
            new Uri($"/api/tasks/{task!.Id}/status", UriKind.Relative),
            new ChangeTaskStatusRequest { NewStatus = "Done" });

        await AssertProblemAsync(badTransition, HttpStatusCode.UnprocessableEntity);
        var json = (await badTransition.Content.ReadAsStringAsync()).ToLowerInvariant();
        json.Should().Contain("cannot transition");
        json.Should().Contain("todo");
    }

    [Fact]
    public async Task List_tasks_second_page_returns_expected_slice()
    {
        var client = await CreateAuthenticatedClientAsync($"{Guid.NewGuid():N}@test.local");
        var tomorrow = DateTime.UtcNow.Date.AddDays(1);
        for (var i = 0; i < 5; i++)
        {
            await client.PostAsJsonAsync(
                new Uri("/api/tasks", UriKind.Relative),
                new CreateTaskRequest { Title = $"Task {i}", DueDate = tomorrow });
        }

        var page1 = await client.GetFromJsonAsync<PagedResult<TaskSummaryDto>>(
            new Uri("/api/tasks?page=1&pageSize=2&sortBy=title&sortDir=asc", UriKind.Relative),
            JsonOptions);
        var page2 = await client.GetFromJsonAsync<PagedResult<TaskSummaryDto>>(
            new Uri("/api/tasks?page=2&pageSize=2&sortBy=title&sortDir=asc", UriKind.Relative),
            JsonOptions);

        page1.Should().NotBeNull();
        page2.Should().NotBeNull();
        page1!.TotalCount.Should().Be(5);
        page1.Items.Should().HaveCount(2);
        page2!.Items.Should().HaveCount(2);
        page1.HasNextPage.Should().BeTrue();
        page2.HasPreviousPage.Should().BeTrue();
    }

    [Fact]
    public async Task Problem_details_include_trace_id_for_application_errors()
    {
        var client = await CreateAuthenticatedClientAsync($"{Guid.NewGuid():N}@test.local");
        var response = await client.GetAsync(new Uri("/api/tasks?status=Bad", UriKind.Relative));
        await AssertProblemAsync(response, HttpStatusCode.BadRequest);

        var root = await ReadProblemRootAsync(response);
        root.TryGetProperty("traceId", out var traceProp).Should().BeTrue();
        traceProp.GetString().Should().NotBeNullOrWhiteSpace();
    }

    private static void AssertProblemMediaType(HttpResponseMessage response, bool expectProblem)
    {
        var media = response.Content.Headers.ContentType?.MediaType;
        if (expectProblem)
        {
            media.Should().Be("application/problem+json");
        }
    }

    private static async Task AssertProblemAsync(HttpResponseMessage response, HttpStatusCode expected)
    {
        response.StatusCode.Should().Be(expected);
        response.Content.Headers.ContentType?.MediaType.Should().Be("application/problem+json");
        var root = await ReadProblemRootAsync(response);
        root.GetProperty("status").GetInt32().Should().Be((int)expected);
        root.TryGetProperty("traceId", out _).Should().BeTrue();
    }

    private static async Task<JsonElement> ReadProblemRootAsync(HttpResponseMessage response)
    {
        var json = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(json);
        return doc.RootElement.Clone();
    }

    private async Task<HttpClient> CreateAuthenticatedClientAsync(string email)
    {
        var client = CreateClient();
        var registerResponse = await client.PostAsJsonAsync(
            new Uri("/api/auth/register", UriKind.Relative),
            new RegisterRequest
            {
                Email = email,
                Password = "sufficiently-long-password-1",
                Name = "Test User"
            });
        registerResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        var auth = await registerResponse.Content.ReadFromJsonAsync<AuthResponse>(JsonOptions);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth!.Token);
        return client;
    }

    private async Task<Guid> CreateTaskAsUserAsync(string email, string title)
    {
        var client = await CreateAuthenticatedClientAsync(email);
        var tomorrow = DateTime.UtcNow.Date.AddDays(1);
        var created = await client.PostAsJsonAsync(
            new Uri("/api/tasks", UriKind.Relative),
            new CreateTaskRequest { Title = title, DueDate = tomorrow });
        created.StatusCode.Should().Be(HttpStatusCode.Created);
        var dto = await created.Content.ReadFromJsonAsync<TaskDto>(JsonOptions);
        return dto!.Id;
    }
}
