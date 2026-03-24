using Microsoft.AspNetCore.Mvc;

namespace RepApp.API.Controllers.Sistema;

[ApiController]
[Route("api")]
public class HealthController : ControllerBase
{
    private const string ApiVersion = "1.0.0";

    /// <summary>
    /// Health check endpoint - no authentication required
    /// Returns system status and version information
    /// </summary>
    /// <returns>System status and version</returns>
    [HttpGet("health")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult Health()
    {
        return Ok(new 
        { 
            status = "ok", 
            version = ApiVersion,
            timestamp = DateTime.UtcNow
        });
    }
}
