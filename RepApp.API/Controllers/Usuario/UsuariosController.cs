using Microsoft.AspNetCore.Mvc;
using RepApp.Application.DTOs.Usuario;
using RepApp.Application.UseCases.Usuario;
using RepApp.API.Middleware;

namespace RepApp.API.Controllers.Usuario;

[ApiController]
[Route("api/v1/usuarios")]
public class UsuariosController : ControllerBase
{
    private readonly ObtenerUsuariosPorRolUseCase _obtenerUsuariosPorRolUseCase;
    private readonly CrearUsuarioUseCase _crearUsuarioUseCase;
    private readonly ActualizarUsuarioUseCase _actualizarUsuarioUseCase;
    private readonly ILogger<UsuariosController> _logger;

    public UsuariosController(
        ObtenerUsuariosPorRolUseCase obtenerUsuariosPorRolUseCase,
        CrearUsuarioUseCase crearUsuarioUseCase,
        ActualizarUsuarioUseCase actualizarUsuarioUseCase,
        ILogger<UsuariosController> logger)
    {
        _obtenerUsuariosPorRolUseCase = obtenerUsuariosPorRolUseCase;
        _crearUsuarioUseCase = crearUsuarioUseCase;
        _actualizarUsuarioUseCase = actualizarUsuarioUseCase;
        _logger = logger;
    }

    /// <summary>
    /// Get all usuarios with optional filtering by rol
    /// </summary>
    /// <param name="rolNombre">Optional rol name to filter results (Técnico or Administrador)</param>
    /// <returns>List of usuarios</returns>
    [HttpGet]
    [RoleAuthorization("Administrador")]
    [ProducesResponseType(typeof(List<UsuarioDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<List<UsuarioDto>>> GetUsuarios([FromQuery] string? rolNombre = null)
    {
        try
        {
            // Call use case
            var usuarios = await _obtenerUsuariosPorRolUseCase.ExecuteAsync(rolNombre);

            // Add X-API-Version header
            Response.Headers.Add("X-API-Version", "1.0.0");

            return Ok(usuarios);
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Invalid rol name: {RolNombre}", rolNombre);
            return BadRequest(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error getting usuarios");
            return StatusCode(500, new { error = "An unexpected error occurred" });
        }
    }

    /// <summary>
    /// Create a new usuario
    /// </summary>
    /// <param name="request">Usuario creation request</param>
    /// <returns>Created usuario</returns>
    [HttpPost]
    [RoleAuthorization("Administrador")]
    [ProducesResponseType(typeof(UsuarioDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<UsuarioDto>> CreateUsuario([FromBody] CrearUsuarioRequest request)
    {
        try
        {
            // Validate request body
            if (request == null)
            {
                return BadRequest(new { error = "Request body is required" });
            }

            // Call use case
            var createdUsuario = await _crearUsuarioUseCase.ExecuteAsync(request);

            // Add X-API-Version header
            Response.Headers.Add("X-API-Version", "1.0.0");

            // Return 201 Created
            return CreatedAtAction(
                nameof(GetUsuarios),
                new { rolNombre = createdUsuario.Rol },
                createdUsuario);
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Invalid usuario creation request");
            return BadRequest(new { error = ex.Message, field = ex.ParamName });
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Usuario creation failed");
            return BadRequest(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error creating usuario");
            return StatusCode(500, new { error = "An unexpected error occurred" });
        }
    }

    /// <summary>
    /// Update an existing usuario
    /// </summary>
    /// <param name="id">Usuario ID</param>
    /// <param name="request">Update request with fields to modify</param>
    /// <returns>Updated usuario</returns>
    [HttpPut("{id}")]
    [RoleAuthorization("Administrador")]
    [ProducesResponseType(typeof(UsuarioDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UsuarioDto>> UpdateUsuario(Guid id, [FromBody] ActualizarUsuarioRequest request)
    {
        try
        {
            // Validate request body
            if (request == null)
            {
                return BadRequest(new { error = "Request body is required" });
            }

            // Validate ID
            if (id == Guid.Empty)
            {
                return BadRequest(new { error = "Invalid usuario ID" });
            }

            // Call use case
            var updatedUsuario = await _actualizarUsuarioUseCase.ExecuteAsync(id, request);

            // Add X-API-Version header
            Response.Headers.Add("X-API-Version", "1.0.0");

            // Return 200 OK
            return Ok(updatedUsuario);
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Usuario update failed for ID: {UsuarioId}", id);
            return NotFound(new { error = ex.Message });
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Invalid usuario update request");
            return BadRequest(new { error = ex.Message, field = ex.ParamName });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error updating usuario");
            return StatusCode(500, new { error = "An unexpected error occurred" });
        }
    }
}
