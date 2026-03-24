using Microsoft.AspNetCore.Mvc;
using RepApp.API.Middleware;

namespace RepApp.Tests.Middleware;

[ApiController]
[Route("api/v1/test")]
public class TestController : ControllerBase
{
    [HttpGet]
    public IActionResult Get()
    {
        return Ok(new { message = "Test endpoint" });
    }

    [HttpGet("protected")]
    public IActionResult Protected()
    {
        var userId = HttpContext.Items["UserId"];
        var roleName = HttpContext.Items["RoleName"];
        
        return Ok(new 
        { 
            message = "Access granted",
            userId = userId,
            roleName = roleName
        });
    }

    [HttpGet("admin-only")]
    [RoleAuthorization("Administrador")]
    public IActionResult AdminOnly()
    {
        return Ok(new { message = "Admin access granted" });
    }

    [HttpGet("tecnico-only")]
    [RoleAuthorization("Tecnico")]
    public IActionResult TecnicoOnly()
    {
        return Ok(new { message = "Tecnico access granted" });
    }
}
