using Microsoft.AspNetCore.Mvc;
using RepApp.Application.DTOs.Autenticacion;
using RepApp.Application.UseCases.Autenticacion;

namespace RepApp.API.Controllers.Autenticacion;

[ApiController]
[Route("api/v1/auth")]
public class AuthController : ControllerBase
{
    private readonly AutenticarUsuarioUseCase _autenticarUsuarioUseCase;
    private readonly RefrescarTokenUseCase _refrescarTokenUseCase;
    private readonly CerrarSesionUseCase _cerrarSesionUseCase;
    private readonly ILogger<AuthController> _logger;

    public AuthController(
        AutenticarUsuarioUseCase autenticarUsuarioUseCase,
        RefrescarTokenUseCase refrescarTokenUseCase,
        CerrarSesionUseCase cerrarSesionUseCase,
        ILogger<AuthController> logger)
    {
        _autenticarUsuarioUseCase = autenticarUsuarioUseCase;
        _refrescarTokenUseCase = refrescarTokenUseCase;
        _cerrarSesionUseCase = cerrarSesionUseCase;
        _logger = logger;
    }

    /// <summary>
    /// Authenticate user with email and password
    /// </summary>
    /// <param name="request">Login credentials</param>
    /// <returns>Access token, refresh token, and user information</returns>
    [HttpPost("login")]
    [ProducesResponseType(typeof(AutenticarUsuarioResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login([FromBody] AutenticarUsuarioRequest request)
    {
        try
        {
            // Validate request body
            if (request == null)
            {
                return BadRequest(new { error = "Request body is required" });
            }

            if (string.IsNullOrWhiteSpace(request.Email))
            {
                return BadRequest(new { error = "Email is required" });
            }

            if (string.IsNullOrWhiteSpace(request.Password))
            {
                return BadRequest(new { error = "Password is required" });
            }

            // Call use case
            var response = await _autenticarUsuarioUseCase.ExecuteAsync(request);

            return Ok(response);
        }
        catch (UnauthorizedAccessException ex)
        {
            _logger.LogWarning(ex, "Login failed for email: {Email}", request?.Email);
            return Unauthorized(new { error = ex.Message });
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Invalid login request");
            return BadRequest(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error during login");
            return StatusCode(500, new { error = "An unexpected error occurred" });
        }
    }

    /// <summary>
    /// Refresh access token using refresh token
    /// </summary>
    /// <param name="request">Refresh token</param>
    /// <returns>New access token and refresh token</returns>
    [HttpPost("refresh")]
    [ProducesResponseType(typeof(RefrescarTokenResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Refresh([FromBody] RefrescarTokenRequest request)
    {
        try
        {
            // Validate request body
            if (request == null)
            {
                return BadRequest(new { error = "Request body is required" });
            }

            if (string.IsNullOrWhiteSpace(request.RefreshToken))
            {
                return BadRequest(new { error = "Refresh token is required" });
            }

            // Call use case
            var response = await _refrescarTokenUseCase.ExecuteAsync(request);

            return Ok(response);
        }
        catch (UnauthorizedAccessException ex)
        {
            _logger.LogWarning(ex, "Token refresh failed");
            return Unauthorized(new { error = ex.Message });
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Invalid refresh request");
            return BadRequest(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error during token refresh");
            return StatusCode(500, new { error = "An unexpected error occurred" });
        }
    }

    /// <summary>
    /// Logout user by revoking refresh token
    /// </summary>
    /// <param name="request">Refresh token to revoke</param>
    /// <returns>Success response</returns>
    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Logout([FromBody] CerrarSesionRequest request)
    {
        try
        {
            // Validate request body
            if (request == null)
            {
                return BadRequest(new { error = "Request body is required" });
            }

            if (string.IsNullOrWhiteSpace(request.RefreshToken))
            {
                return BadRequest(new { error = "Refresh token is required" });
            }

            // Call use case
            await _cerrarSesionUseCase.ExecuteAsync(request);

            return Ok(new { success = true, message = "Logout successful" });
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Invalid logout request");
            return BadRequest(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error during logout");
            return StatusCode(500, new { error = "An unexpected error occurred" });
        }
    }
}
