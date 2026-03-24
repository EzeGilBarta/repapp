using Microsoft.EntityFrameworkCore;
using RepApp.Application.Interfaces;
using RepApp.Domain.Entities.HojaDeRuta;
using RepApp.Domain.Entities.Autenticacion;
using RepApp.Domain.Entities.Sistema;
using RepApp.Infrastructure.Data;

namespace RepApp.Infrastructure.Repositories;

public class RefreshTokenRepository : IRefreshTokenRepository
{
    private readonly SecurityDbContext _context;

    public RefreshTokenRepository(SecurityDbContext context)
    {
        _context = context;
    }

    public async Task<RefreshToken?> GetByTokenHashAsync(string tokenHash)
    {
        return await _context.RefreshTokens
            .Include(rt => rt.Usuario)
            .FirstOrDefaultAsync(rt => rt.TokenHash == tokenHash);
    }

    public async Task<List<RefreshToken>> GetByUsuarioIdAsync(Guid usuarioId)
    {
        return await _context.RefreshTokens
            .Where(rt => rt.UsuarioId == usuarioId)
            .OrderByDescending(rt => rt.CreatedAt)
            .ToListAsync();
    }

    public async Task<RefreshToken> CreateAsync(RefreshToken refreshToken)
    {
        _context.RefreshTokens.Add(refreshToken);
        await _context.SaveChangesAsync();
        return refreshToken;
    }

    public async Task RevokeAsync(string tokenHash)
    {
        var token = await GetByTokenHashAsync(tokenHash);
        if (token != null)
        {
            token.Revocar();
            await _context.SaveChangesAsync();
        }
    }

    public async Task RevokeAllByUsuarioIdAsync(Guid usuarioId)
    {
        var tokens = await GetByUsuarioIdAsync(usuarioId);
        foreach (var token in tokens)
        {
            if (!token.Revoked)
            {
                token.Revocar();
            }
        }
        await _context.SaveChangesAsync();
    }
}
