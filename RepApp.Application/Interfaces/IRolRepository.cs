using RepApp.Domain.Entities.Autenticacion;

namespace RepApp.Application.Interfaces;

public interface IRolRepository
{
    Task<Rol?> GetByIdAsync(Guid id);
    Task<Rol?> GetByNombreAsync(string nombre);
    Task<List<Rol>> GetAllAsync();
    Task<Rol> CreateAsync(Rol rol);
    Task<Rol> UpdateAsync(Rol rol);
}
