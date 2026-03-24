using RepApp.Application.Interfaces;

namespace RepApp.Application.UseCases.Usuario;

public class DesactivarUsuarioUseCase
{
    private readonly IUsuarioRepository _usuarioRepository;
    private readonly IRefreshTokenRepository _refreshTokenRepository;

    public DesactivarUsuarioUseCase(
        IUsuarioRepository usuarioRepository,
        IRefreshTokenRepository refreshTokenRepository)
    {
        _usuarioRepository = usuarioRepository;
        _refreshTokenRepository = refreshTokenRepository;
    }

    public async Task ExecuteAsync(Guid usuarioId)
    {
        // Get existing usuario
        var usuario = await _usuarioRepository.GetByIdAsync(usuarioId);
        if (usuario == null)
        {
            throw new InvalidOperationException($"Usuario con ID {usuarioId} no encontrado");
        }

        // Set activo = false (soft delete)
        usuario.Desactivar();
        await _usuarioRepository.UpdateAsync(usuario);

        // Revoke all user's Refresh Tokens
        await _refreshTokenRepository.RevokeAllByUsuarioIdAsync(usuarioId);
    }
}
