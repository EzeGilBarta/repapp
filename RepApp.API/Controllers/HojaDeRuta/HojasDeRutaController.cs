using Microsoft.AspNetCore.Mvc;
using RepApp.Application.DTOs.HojaDeRuta;
using RepApp.Application.UseCases.HojaDeRuta;
using RepApp.API.Middleware;
using System.Security.Claims;

namespace RepApp.API.Controllers.HojaDeRuta;

[ApiController]
[Route("api/v1/hojas-ruta")]
public class HojasDeRutaController : ControllerBase
{
    private readonly ObtenerTodasHojasDeRutaUseCase _obtenerTodasHojasDeRutaUseCase;
    private readonly CrearHojaDeRutaUseCase _crearHojaDeRutaUseCase;
    private readonly ModificarHojaDeRutaUseCase _modificarHojaDeRutaUseCase;
    private readonly AsignarTecnicoUseCase _asignarTecnicoUseCase;

    public HojasDeRutaController(
        ObtenerTodasHojasDeRutaUseCase obtenerTodasHojasDeRutaUseCase,
        CrearHojaDeRutaUseCase crearHojaDeRutaUseCase,
        ModificarHojaDeRutaUseCase modificarHojaDeRutaUseCase,
        AsignarTecnicoUseCase asignarTecnicoUseCase)
    {
        _obtenerTodasHojasDeRutaUseCase = obtenerTodasHojasDeRutaUseCase;
        _crearHojaDeRutaUseCase = crearHojaDeRutaUseCase;
        _modificarHojaDeRutaUseCase = modificarHojaDeRutaUseCase;
        _asignarTecnicoUseCase = asignarTecnicoUseCase;
    }

    /// <summary>
    /// Get all hojas de ruta with optional filtering by técnico
    /// </summary>
    /// <param name="tecnicoId">Optional técnico ID to filter results</param>
    /// <returns>List of hojas de ruta</returns>
    [HttpGet]
    [RoleAuthorization("Tecnico", "Administrador")]
    public async Task<ActionResult<List<HojaDeRutaDto>>> GetHojasDeRuta(
        [FromQuery] Guid? tecnicoId = null,
        [FromQuery] string? fechaDesde = null,
        [FromQuery] string? fechaHasta = null)
    {
        try
        {
            var userRole = User.FindFirst(ClaimTypes.Role)?.Value;
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (string.IsNullOrEmpty(userRole) || string.IsNullOrEmpty(userId))
            {
                return Unauthorized(new { message = "Usuario no autenticado" });
            }

            DateOnly? desde = DateOnly.TryParse(fechaDesde, out var d) ? d : null;
            DateOnly? hasta = DateOnly.TryParse(fechaHasta, out var h) ? h : null;

            // Técnico always sees only their own hojas
            if (userRole.Equals("Tecnico", StringComparison.OrdinalIgnoreCase))
            {
                if (!Guid.TryParse(userId, out var userGuid))
                {
                    return BadRequest(new { message = "ID de usuario inválido" });
                }

                var hojasTecnico = await _obtenerTodasHojasDeRutaUseCase.ExecuteAsync(userGuid, desde, hasta);
                return Ok(hojasTecnico);
            }

            // Administrador: all hojas or filtered by tecnicoId
            var hojas = await _obtenerTodasHojasDeRutaUseCase.ExecuteAsync(tecnicoId, desde, hasta);
            return Ok(hojas);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Error interno del servidor", detail = ex.Message });
        }
    }

    /// <summary>
    /// Create a new hoja de ruta
    /// </summary>
    /// <param name="request">Hoja de ruta creation request</param>
    /// <returns>Created hoja de ruta</returns>
    [HttpPost]
    [RoleAuthorization("Administrador")]
    public async Task<ActionResult<HojaDeRutaDto>> CreateHojaDeRuta([FromBody] CrearHojaDeRutaRequest request)
    {
        try
        {
            // Validate request body
            if (request == null)
            {
                return BadRequest(new { message = "El cuerpo de la solicitud es requerido" });
            }

            // Execute use case
            var createdHoja = await _crearHojaDeRutaUseCase.ExecuteAsync(request);

            // Return 201 Created with created hoja
            return CreatedAtAction(
                nameof(GetHojasDeRuta),
                new { tecnicoId = createdHoja.TecnicoId },
                createdHoja);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message, field = ex.ParamName });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Error interno del servidor", detail = ex.Message });
        }
    }

    /// <summary>
    /// Modify an existing hoja de ruta
    /// </summary>
    /// <param name="id">Hoja de ruta ID</param>
    /// <param name="request">Modification request with changes to apply</param>
    /// <returns>Updated hoja de ruta</returns>
    [HttpPut("{id}")]
    [RoleAuthorization("Administrador")]
    public async Task<ActionResult<HojaDeRutaDto>> ModificarHojaDeRuta(Guid id, [FromBody] ModificarHojaDeRutaRequest request)
    {
        try
        {
            // Validate request body
            if (request == null)
            {
                return BadRequest(new { message = "El cuerpo de la solicitud es requerido" });
            }

            // Validate ID
            if (id == Guid.Empty)
            {
                return BadRequest(new { message = "El ID de la hoja de ruta es inválido" });
            }

            // Execute use case
            var updatedHoja = await _modificarHojaDeRutaUseCase.ExecuteAsync(id, request);

            // Return 200 OK
            return Ok(updatedHoja);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message, field = ex.ParamName });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Error interno del servidor", detail = ex.Message });
        }
    }

    /// <summary>
    /// Assign a técnico to a hoja de ruta
    /// </summary>
    /// <param name="id">Hoja de ruta ID</param>
    /// <param name="request">Assignment request with técnico ID</param>
    /// <returns>Updated hoja de ruta</returns>
    [HttpPut("{id}/asignar")]
    [RoleAuthorization("Administrador")]
    public async Task<ActionResult<HojaDeRutaDto>> AsignarTecnico(Guid id, [FromBody] AsignarTecnicoRequest request)
    {
        try
        {
            // Validate request body
            if (request == null)
            {
                return BadRequest(new { message = "El cuerpo de la solicitud es requerido" });
            }

            // Validate ID
            if (id == Guid.Empty)
            {
                return BadRequest(new { message = "El ID de la hoja de ruta es inválido" });
            }

            // Execute use case
            var updatedHoja = await _asignarTecnicoUseCase.ExecuteAsync(id, request);

            // Return 200 OK
            return Ok(updatedHoja);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message, field = ex.ParamName });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Error interno del servidor", detail = ex.Message });
        }
    }
}
