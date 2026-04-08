using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskManager.Api.Contracts;
using TaskManager.Api.Extensions;
using TaskManager.Application.Common;
using TaskManager.Application.DTOs;
using TaskManager.Application.Tasks.ChangeStatus;
using TaskManager.Application.Tasks.Create;
using TaskManager.Application.Tasks.Delete;
using TaskManager.Application.Tasks.GetById;
using TaskManager.Application.Tasks.List;
using TaskManager.Application.Tasks.Update;

namespace TaskManager.Api.Controllers;

[ApiController]
[Route("api/tasks")]
[Authorize]
public sealed class TasksController : ControllerBase
{
    /// <summary>JavaScript <c>Date.getTimezoneOffset()</c> — aligns "today" with the browser calendar.</summary>
    internal const string TimezoneOffsetMinutesHeader = "X-Timezone-Offset-Minutes";

    private readonly CreateTaskHandler _create;
    private readonly GetTaskHandler _get;
    private readonly ListTasksHandler _list;
    private readonly UpdateTaskHandler _update;
    private readonly DeleteTaskHandler _delete;
    private readonly ChangeTaskStatusHandler _changeStatus;

    public TasksController(
        CreateTaskHandler create,
        GetTaskHandler get,
        ListTasksHandler list,
        UpdateTaskHandler update,
        DeleteTaskHandler delete,
        ChangeTaskStatusHandler changeStatus)
    {
        _create = create;
        _get = get;
        _list = list;
        _update = update;
        _delete = delete;
        _changeStatus = changeStatus;
    }

    [HttpPost]
    [ProducesResponseType(typeof(TaskDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Create([FromBody] CreateTaskRequest body, CancellationToken cancellationToken)
    {
        var userId = RequireUserId();
        if (userId is null)
        {
            return Unauthorized();
        }

        var result = await _create.HandleAsync(
            new CreateTaskCommand
            {
                UserId = userId.Value,
                Title = body.Title,
                Description = body.Description,
                DueDate = body.DueDate,
                ClientTimezoneOffsetMinutes = TryParseTimezoneOffsetMinutes()
            },
            cancellationToken).ConfigureAwait(false);

        return this.ToCreatedResult(result, "GetTask", t => new { id = t.Id });
    }

    [HttpGet("{id:guid}", Name = "GetTask")]
    [ProducesResponseType(typeof(TaskDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var userId = RequireUserId();
        if (userId is null)
        {
            return Unauthorized();
        }

        var result = await _get.HandleAsync(
            new GetTaskQuery { TaskId = id, UserId = userId.Value },
            cancellationToken).ConfigureAwait(false);

        return this.ToActionResult(result, Ok);
    }

    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<TaskSummaryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> List(
        [FromQuery] string? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? sortBy = null,
        [FromQuery] string? sortDir = null,
        CancellationToken cancellationToken = default)
    {
        var userId = RequireUserId();
        if (userId is null)
        {
            return Unauthorized();
        }

        var result = await _list.HandleAsync(
            new ListTasksQuery
            {
                UserId = userId.Value,
                StatusFilter = status,
                Page = page,
                PageSize = pageSize,
                SortBy = sortBy,
                SortDir = sortDir
            },
            cancellationToken).ConfigureAwait(false);

        return this.ToActionResult(result, Ok);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(TaskDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateTaskRequest body, CancellationToken cancellationToken)
    {
        var userId = RequireUserId();
        if (userId is null)
        {
            return Unauthorized();
        }

        var result = await _update.HandleAsync(
            new UpdateTaskCommand
            {
                TaskId = id,
                UserId = userId.Value,
                Title = body.Title,
                Description = body.Description,
                DueDate = body.DueDate,
                ClientTimezoneOffsetMinutes = TryParseTimezoneOffsetMinutes()
            },
            cancellationToken).ConfigureAwait(false);

        return this.ToActionResult(result, Ok);
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var userId = RequireUserId();
        if (userId is null)
        {
            return Unauthorized();
        }

        var result = await _delete.HandleAsync(
            new DeleteTaskCommand { TaskId = id, UserId = userId.Value },
            cancellationToken).ConfigureAwait(false);

        return this.ToActionResult(result, () => NoContent());
    }

    [HttpPatch("{id:guid}/status")]
    [ProducesResponseType(typeof(TaskDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> ChangeStatus(
        Guid id,
        [FromBody] ChangeTaskStatusRequest body,
        CancellationToken cancellationToken)
    {
        var userId = RequireUserId();
        if (userId is null)
        {
            return Unauthorized();
        }

        var result = await _changeStatus.HandleAsync(
            new ChangeTaskStatusCommand
            {
                TaskId = id,
                UserId = userId.Value,
                NewStatus = body.NewStatus
            },
            cancellationToken).ConfigureAwait(false);

        return this.ToActionResult(result, Ok);
    }

    private Guid? RequireUserId()
    {
        var v = User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
        return Guid.TryParse(v, out var id) ? id : null;
    }

    private int? TryParseTimezoneOffsetMinutes()
    {
        if (!Request.Headers.TryGetValue(TimezoneOffsetMinutesHeader, out var values))
        {
            return null;
        }

        var s = values.ToString();
        if (string.IsNullOrWhiteSpace(s) ||
            !int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out var m))
        {
            return null;
        }

        // JS getTimezoneOffset() is typically within ±720; allow a bit of slack for edge zones.
        if (m is < -840 or > 840)
        {
            return null;
        }

        return m;
    }
}
