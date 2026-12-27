using Microsoft.AspNetCore.Mvc;

namespace OISM.WebApi.Controllers;

/// <summary>
/// Minimal system status controller for verifying API bootstrap (OISM-18).
/// </summary>
[ApiController]
[Route("api/v1/system")]
public class SystemController : ControllerBase
{
    [HttpGet("ping")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult Ping()
    {
        return Ok(new
        {
            service = "OISM.WebApi",
            version = "v1",
            status = "running",
            utcTime = DateTimeOffset.UtcNow
        });
    }
}
