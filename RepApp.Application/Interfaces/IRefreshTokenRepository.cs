using RepApp.Domain.Entities.HojaDeRuta;
using RepApp.Domain.Entities.Autenticacion;

namespace RepApp.Application.Interfaces;

public interface IRefreshTokenRepository
{
    Task<RefreshToken?> GetByTokenHashAsync(string tokenHash);
    Task<List<RefreshToken>> GetByUsuarioIdAsync(Guid usuarioId);
    Task<RefreshToken> CreateAsync(RefreshToken refreshToken);
    Task RevokeAsync(string tokenHash);
    Task RevokeAllByUsuarioIdAsync(Guid usuarioId);
}
