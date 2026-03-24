using RepApp.Domain.Entities.HojaDeRuta;
using RepApp.Domain.Entities.Autenticacion;
using RepApp.Domain.ValueObjects;

namespace RepApp.Application.Interfaces;

public interface IUsuarioRepository
{
    Task<Usuario?> GetByIdAsync(Guid id);
    Task<Usuario?> GetByEmailAsync(Email email);
    Task<List<Usuario>> GetByRolAsync(Guid rolId);
    Task<List<Usuario>> GetAllAsync();
    Task<Usuario> CreateAsync(Usuario usuario);
    Task<Usuario> UpdateAsync(Usuario usuario);
    Task DesactivarAsync(Guid id);
}
