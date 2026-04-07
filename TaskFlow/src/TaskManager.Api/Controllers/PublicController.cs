using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskManager.Api.Contracts;

namespace TaskManager.Api.Controllers;

[ApiController]
[Route("api/public")]
[AllowAnonymous]
public sealed class PublicController : ControllerBase
{
    /// <summary>Simple health probe for load balancers and compose.</summary>
    [HttpGet("status")]
    [ProducesResponseType(typeof(PublicStatusResponse), StatusCodes.Status200OK)]
    public ActionResult<PublicStatusResponse> Status()
    {
        return Ok(new PublicStatusResponse("healthy", DateTimeOffset.UtcNow));
    }

    /// <summary>Reports the deployed API version.</summary>
    [HttpGet("version")]
    [ProducesResponseType(typeof(PublicVersionResponse), StatusCodes.Status200OK)]
    public ActionResult<PublicVersionResponse> Version()
    {
        return Ok(new PublicVersionResponse("1.0.0"));
    }
}
