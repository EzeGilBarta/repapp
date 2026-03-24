using RepApp.Application.DTOs.Usuario;
using RepApp.Application.Interfaces;

namespace RepApp.Application.UseCases.Usuario;

public class ActualizarUsuarioUseCase
{
    private readonly IUsuarioRepository _usuarioRepository;

    public ActualizarUsuarioUseCase(IUsuarioRepository usuarioRepository)
    {
        _usuarioRepository = usuarioRepository;
    }

    public async Task<UsuarioDto> ExecuteAsync(Guid usuarioId, ActualizarUsuarioRequest request)
    {
        // Get existing usuario
        var usuario = await _usuarioRepository.GetByIdAsync(usuarioId);
        if (usuario == null)
        {
            throw new InvalidOperationException($"Usuario con ID {usuarioId} no encontrado");
        }

        // Update only provided fields
        if (request.Nombre != null || request.Apellido != null)
        {
            usuario.ActualizarDatos(request.Nombre, request.Apellido);
        }

        // Handle activo status change
        if (request.Activo.HasValue)
        {
            if (!request.Activo.Value && usuario.Activo)
            {
                // Deactivating user
                usuario.Desactivar();
            }
            // Note: Reactivating a user would require a separate method on the entity
            // For now, we only support deactivation through this field
        }

        // Persist changes
        var updatedUsuario = await _usuarioRepository.UpdateAsync(usuario);

        // Reload to get navigation properties
        var usuarioWithRol = await _usuarioRepository.GetByIdAsync(updatedUsuario.Id);

        // Return DTO
        return MapToDto(usuarioWithRol!);
    }

    private UsuarioDto MapToDto(Domain.Entities.Autenticacion.Usuario usuario)
    {
        return new UsuarioDto
        {
            Id = usuario.Id,
            Email = usuario.Email.Value,
            Nombre = usuario.Nombre,
            Apellido = usuario.Apellido,
            Rol = usuario.Rol?.Nombre ?? string.Empty,
            RolId = usuario.RolId,
            Activo = usuario.Activo,
            CreatedAt = usuario.CreatedAt,
            UpdatedAt = usuario.UpdatedAt
        };
    }
}
