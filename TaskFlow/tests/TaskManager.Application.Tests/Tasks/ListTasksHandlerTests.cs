using FluentAssertions;
using Moq;
using TaskManager.Application.Common;
using TaskManager.Application.Tasks.List;
using TaskManager.Domain;
using DomainTask = TaskManager.Domain.Aggregates.Tasks.Task;
using DomainTaskStatus = TaskManager.Domain.ValueObjects.TaskStatus;

namespace TaskManager.Application.Tests.Tasks;

public sealed class ListTasksHandlerTests
{
    private readonly Mock<ITaskRepository> _tasks = new();

    private ListTasksHandler CreateSut() => new(_tasks.Object);

    [Fact]
    public async Task HandleAsync_UserFilter_QueriesOnlyAuthenticatedUser()
    {
        var userId = Guid.NewGuid();
        _tasks.Setup(x => x.CountByUserIdAsync(userId, null, It.IsAny<CancellationToken>())).ReturnsAsync(0);
        _tasks.Setup(x => x.GetByUserIdPagedAsync(userId, null, 1, 20, TaskListSort.Default, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<DomainTask>());

        var sut = CreateSut();
        await sut.HandleAsync(new ListTasksQuery { UserId = userId, Page = 1, PageSize = 20 });

        _tasks.Verify(
            x => x.GetByUserIdPagedAsync(userId, null, 1, 20, It.Is<TaskListSort>(s => s.Equals(TaskListSort.Default)), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task HandleAsync_StatusFilter_PassesStatusToRepository()
    {
        var userId = Guid.NewGuid();
        _tasks.Setup(x => x.CountByUserIdAsync(userId, DomainTaskStatus.Todo, It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);
        _tasks.Setup(x => x.GetByUserIdPagedAsync(userId, DomainTaskStatus.Todo, 1, 20, TaskListSort.Default, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<DomainTask>());

        var sut = CreateSut();
        await sut.HandleAsync(new ListTasksQuery { UserId = userId, StatusFilter = "Todo", Page = 1, PageSize = 20 });

        _tasks.Verify(
            x => x.GetByUserIdPagedAsync(
                userId,
                DomainTaskStatus.Todo,
                1,
                20,
                It.Is<TaskListSort>(s => s.Equals(TaskListSort.Default)),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task HandleAsync_SortByTitleAsc_PassesSortToRepository()
    {
        var userId = Guid.NewGuid();
        var expectedSort = new TaskListSort(TaskSortField.Title, Descending: false);
        _tasks.Setup(x => x.CountByUserIdAsync(userId, null, It.IsAny<CancellationToken>())).ReturnsAsync(0);
        _tasks.Setup(x => x.GetByUserIdPagedAsync(userId, null, 1, 20, expectedSort, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<DomainTask>());

        var sut = CreateSut();
        await sut.HandleAsync(new ListTasksQuery
        {
            UserId = userId,
            Page = 1,
            PageSize = 20,
            SortBy = "title",
            SortDir = "asc"
        });

        _tasks.Verify(
            x => x.GetByUserIdPagedAsync(userId, null, 1, 20, It.Is<TaskListSort>(s => s.Equals(expectedSort)), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task HandleAsync_InvalidSortBy_ReturnsValidation()
    {
        var sut = CreateSut();
        var result = await sut.HandleAsync(new ListTasksQuery
        {
            UserId = Guid.NewGuid(),
            Page = 1,
            PageSize = 10,
            SortBy = "priority"
        });

        result.IsSuccess.Should().BeFalse();
        result.Error!.Type.Should().Be(ErrorType.Validation);
    }

    [Fact]
    public async Task HandleAsync_InvalidSortDir_ReturnsValidation()
    {
        var sut = CreateSut();
        var result = await sut.HandleAsync(new ListTasksQuery
        {
            UserId = Guid.NewGuid(),
            Page = 1,
            PageSize = 10,
            SortBy = "title",
            SortDir = "sideways"
        });

        result.IsSuccess.Should().BeFalse();
        result.Error!.Type.Should().Be(ErrorType.Validation);
    }

    [Fact]
    public async Task HandleAsync_Page2_PageSize10_Of25_Returns10Items()
    {
        var userId = Guid.NewGuid();
        var page2 = Enumerable.Range(0, 10)
            .Select(_ => DomainTask.Create(userId, "x", null, DateTime.UtcNow.Date.AddDays(1)))
            .ToList();

        _tasks.Setup(x => x.CountByUserIdAsync(userId, null, It.IsAny<CancellationToken>())).ReturnsAsync(25);
        _tasks.Setup(x => x.GetByUserIdPagedAsync(userId, null, 2, 10, TaskListSort.Default, It.IsAny<CancellationToken>()))
            .ReturnsAsync(page2);

        var sut = CreateSut();
        var result = await sut.HandleAsync(new ListTasksQuery { UserId = userId, Page = 2, PageSize = 10 });

        result.IsSuccess.Should().BeTrue();
        result.Value!.Items.Should().HaveCount(10);
        result.Value.TotalCount.Should().Be(25);
        result.Value.Page.Should().Be(2);
        result.Value.PageSize.Should().Be(10);
        result.Value.HasNextPage.Should().BeTrue();
        result.Value.HasPreviousPage.Should().BeTrue();
    }

    [Fact]
    public async Task HandleAsync_InvalidStatusFilter_ReturnsValidation()
    {
        var sut = CreateSut();
        var result = await sut.HandleAsync(new ListTasksQuery
        {
            UserId = Guid.NewGuid(),
            StatusFilter = "Cancelled",
            Page = 1,
            PageSize = 10
        });

        result.IsSuccess.Should().BeFalse();
        result.Error!.Type.Should().Be(ErrorType.Validation);
    }
}
