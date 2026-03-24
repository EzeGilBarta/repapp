using System.Security.Cryptography;
using System.Text;
using RepApp.Application.DTOs.Autenticacion;
using RepApp.Application.Interfaces;
using RepApp.Domain.Entities.Autenticacion;
using RepApp.Domain.ValueObjects;

namespace RepApp.Application.UseCases.Autenticacion;

public class AutenticarUsuarioUseCase
{
    private readonly IUsuarioRepository _usuarioRepository;
    private readonly IRefreshTokenRepository _refreshTokenRepository;
    private readonly IPasswordHashingService _passwordHashingService;
    private readonly IJwtTokenService _jwtTokenService;

    public AutenticarUsuarioUseCase(
        IUsuarioRepository usuarioRepository,
        IRefreshTokenRepository refreshTokenRepository,
        IPasswordHashingService passwordHashingService,
        IJwtTokenService jwtTokenService)
    {
        _usuarioRepository = usuarioRepository;
        _refreshTokenRepository = refreshTokenRepository;
        _passwordHashingService = passwordHashingService;
        _jwtTokenService = jwtTokenService;
    }

    public async Task<AutenticarUsuarioResponse> ExecuteAsync(AutenticarUsuarioRequest request)
    {
        // Validate email and password
        if (string.IsNullOrWhiteSpace(request.Email))
        {
            throw new ArgumentException("El email es requerido");
        }

        if (string.IsNullOrWhiteSpace(request.Password))
        {
            throw new ArgumentException("La contraseña es requerida");
        }

        // Get user by email
        var email = Email.Crear(request.Email);
        var usuario = await _usuarioRepository.GetByEmailAsync(email);

        if (usuario == null)
        {
            throw new UnauthorizedAccessException("Credenciales inválidas");
        }

        // Check if user is active
        if (!usuario.Activo)
        {
            throw new UnauthorizedAccessException("Usuario desactivado");
        }

        // Verify password
        if (!_passwordHashingService.Verify(request.Password, usuario.PasswordHash))
        {
            throw new UnauthorizedAccessException("Credenciales inválidas");
        }

        // Generate Access Token and Refresh Token
        var accessToken = _jwtTokenService.GenerateAccessToken(
            usuario.Id,
            usuario.RolId,
            usuario.Rol.Nombre,
            usuario.Email.Value
        );

        var refreshToken = _jwtTokenService.GenerateRefreshToken(
            usuario.Id,
            usuario.RolId,
            usuario.Rol.Nombre,
            usuario.Email.Value
        );

        // Store Refresh Token in database
        var refreshTokenHash = ComputeSha256Hash(refreshToken);
        var refreshTokenEntity = RefreshToken.Crear(
            Guid.NewGuid(),
            usuario.Id,
            refreshTokenHash,
            DateTime.UtcNow.AddDays(90)
        );

        await _refreshTokenRepository.CreateAsync(refreshTokenEntity);

        // Return both tokens and user info
        return new AutenticarUsuarioResponse
        {
            AccessToken = accessToken,
            RefreshToken = refreshToken,
            User = new UsuarioDto
            {
                Id = usuario.Id,
                Email = usuario.Email.Value,
                Nombre = usuario.Nombre,
                Apellido = usuario.Apellido,
                Rol = usuario.Rol.Nombre
            }
        };
    }

    private static string ComputeSha256Hash(string rawData)
    {
        using var sha256Hash = SHA256.Create();
        var bytes = sha256Hash.ComputeHash(Encoding.UTF8.GetBytes(rawData));
        var builder = new StringBuilder();
        foreach (var b in bytes)
        {
            builder.Append(b.ToString("x2"));
        }
        return builder.ToString();
    }
}
