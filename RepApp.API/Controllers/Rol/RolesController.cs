using Microsoft.AspNetCore.Mvc;
using RepApp.Application.DTOs.Rol;
using RepApp.Application.UseCases.Rol;
using RepApp.API.Middleware;

namespace RepApp.API.Controllers.Rol;

[ApiController]
[Route("api/v1/roles")]
public class RolesController : ControllerBase
{
    private readonly ObtenerTodosRolesUseCase _obtenerTodosRolesUseCase;
    private readonly ILogger<RolesController> _logger;

    public RolesController(
        ObtenerTodosRolesUseCase obtenerTodosRolesUseCase,
        ILogger<RolesController> logger)
    {
        _obtenerTodosRolesUseCase = obtenerTodosRolesUseCase;
        _logger = logger;
    }

    /// <summary>
    /// Get all roles
    /// </summary>
    /// <returns>List of all roles</returns>
    [HttpGet]
    [RoleAuthorization("Administrador")]
    [ProducesResponseType(typeof(List<RolDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<List<RolDto>>> GetRoles()
    {
        try
        {
            // Call use case
            var roles = await _obtenerTodosRolesUseCase.ExecuteAsync();

            // Add X-API-Version header
            Response.Headers.Add("X-API-Version", "1.0.0");

            return Ok(roles);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error getting roles");
            return StatusCode(500, new { error = "An unexpected error occurred" });
        }
    }
}
