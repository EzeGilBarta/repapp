using RepApp.Application.DTOs.Rol;
using RepApp.Application.Interfaces;

namespace RepApp.Application.UseCases.Rol;

public class ObtenerTodosRolesUseCase
{
    private readonly IRolRepository _rolRepository;

    public ObtenerTodosRolesUseCase(IRolRepository rolRepository)
    {
        _rolRepository = rolRepository;
    }

    public async Task<List<RolDto>> ExecuteAsync()
    {
        // Get all active roles
        var roles = await _rolRepository.GetAllAsync();

        // Return list of roles
        return roles.Select(MapToDto).ToList();
    }

    private RolDto MapToDto(Domain.Entities.Autenticacion.Rol rol)
    {
        return new RolDto
        {
            Id = rol.Id,
            Nombre = rol.Nombre,
            Descripcion = rol.Descripcion,
            Activo = rol.Activo,
            CreatedAt = rol.CreatedAt
        };
    }
}
