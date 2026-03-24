using RepApp.Application.DTOs.Usuario;
using RepApp.Application.Interfaces;

namespace RepApp.Application.UseCases.Usuario;

public class ObtenerUsuariosPorRolUseCase
{
    private readonly IUsuarioRepository _usuarioRepository;
    private readonly IRolRepository _rolRepository;

    public ObtenerUsuariosPorRolUseCase(
        IUsuarioRepository usuarioRepository,
        IRolRepository rolRepository)
    {
        _usuarioRepository = usuarioRepository;
        _rolRepository = rolRepository;
    }

    public async Task<List<UsuarioDto>> ExecuteAsync(string? rolNombre = null)
    {
        List<Domain.Entities.Autenticacion.Usuario> usuarios;

        if (string.IsNullOrWhiteSpace(rolNombre))
        {
            // Return all active usuarios
            usuarios = await _usuarioRepository.GetAllAsync();
        }
        else
        {
            // Query usuarios by rol name
            var rol = await _rolRepository.GetByNombreAsync(rolNombre);
            if (rol == null)
            {
                throw new InvalidOperationException($"Rol '{rolNombre}' no encontrado");
            }

            usuarios = await _usuarioRepository.GetByRolAsync(rol.Id);
        }

        // Return filtered list
        return usuarios.Select(MapToDto).ToList();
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
