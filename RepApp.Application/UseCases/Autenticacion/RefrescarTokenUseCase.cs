using System.Security.Cryptography;
using System.Text;
using RepApp.Application.DTOs.Autenticacion;
using RepApp.Application.Interfaces;
using RepApp.Domain.Entities.Autenticacion;

namespace RepApp.Application.UseCases.Autenticacion;

public class RefrescarTokenUseCase
{
    private readonly IRefreshTokenRepository _refreshTokenRepository;
    private readonly IUsuarioRepository _usuarioRepository;
    private readonly IJwtTokenService _jwtTokenService;

    public RefrescarTokenUseCase(
        IRefreshTokenRepository refreshTokenRepository,
        IUsuarioRepository usuarioRepository,
        IJwtTokenService jwtTokenService)
    {
        _refreshTokenRepository = refreshTokenRepository;
        _usuarioRepository = usuarioRepository;
        _jwtTokenService = jwtTokenService;
    }

    public async Task<RefrescarTokenResponse> ExecuteAsync(RefrescarTokenRequest request)
    {
        // Validate Refresh Token
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            throw new ArgumentException("El refresh token es requerido");
        }

        // Get token from database by hash
        var tokenHash = ComputeSha256Hash(request.RefreshToken);
        var refreshTokenEntity = await _refreshTokenRepository.GetByTokenHashAsync(tokenHash);

        if (refreshTokenEntity == null)
        {
            throw new UnauthorizedAccessException("Refresh token inválido");
        }

        // Validate token is not expired
        if (refreshTokenEntity.EstaExpirado())
        {
            throw new UnauthorizedAccessException("Refresh token expirado");
        }

        // Validate token is not revoked
        if (refreshTokenEntity.Revoked)
        {
            throw new UnauthorizedAccessException("Refresh token revocado");
        }

        // Get user
        var usuario = await _usuarioRepository.GetByIdAsync(refreshTokenEntity.UsuarioId);
        if (usuario == null)
        {
            throw new UnauthorizedAccessException("Usuario no encontrado");
        }

        // Check if user is active
        if (!usuario.Activo)
        {
            throw new UnauthorizedAccessException("Usuario desactivado");
        }

        // Generate new Access Token and Refresh Token
        var newAccessToken = _jwtTokenService.GenerateAccessToken(
            usuario.Id,
            usuario.RolId,
            usuario.Rol.Nombre,
            usuario.Email.Value
        );

        var newRefreshToken = _jwtTokenService.GenerateRefreshToken(
            usuario.Id,
            usuario.RolId,
            usuario.Rol.Nombre,
            usuario.Email.Value
        );

        // Revoke old Refresh Token
        await _refreshTokenRepository.RevokeAsync(tokenHash);

        // Store new Refresh Token
        var newRefreshTokenHash = ComputeSha256Hash(newRefreshToken);
        var newRefreshTokenEntity = RefreshToken.Crear(
            Guid.NewGuid(),
            usuario.Id,
            newRefreshTokenHash,
            DateTime.UtcNow.AddDays(90)
        );

        await _refreshTokenRepository.CreateAsync(newRefreshTokenEntity);

        // Return new tokens
        return new RefrescarTokenResponse
        {
            AccessToken = newAccessToken,
            RefreshToken = newRefreshToken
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
