using System.Security.Cryptography;
using System.Text;
using RepApp.Application.DTOs.Autenticacion;
using RepApp.Application.Interfaces;

namespace RepApp.Application.UseCases.Autenticacion;

public class CerrarSesionUseCase
{
    private readonly IRefreshTokenRepository _refreshTokenRepository;

    public CerrarSesionUseCase(IRefreshTokenRepository refreshTokenRepository)
    {
        _refreshTokenRepository = refreshTokenRepository;
    }

    public async Task ExecuteAsync(CerrarSesionRequest request)
    {
        // Validate Refresh Token
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            throw new ArgumentException("El refresh token es requerido");
        }

        // Revoke Refresh Token (add to revoked tokens list)
        var tokenHash = ComputeSha256Hash(request.RefreshToken);
        await _refreshTokenRepository.RevokeAsync(tokenHash);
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
