using Microsoft.EntityFrameworkCore;
using RepApp.Application.Interfaces;
using RepApp.Domain.Entities.HojaDeRuta;
using RepApp.Domain.Entities.Autenticacion;
using RepApp.Domain.Entities.Sistema;
using RepApp.Infrastructure.Data;

namespace RepApp.Infrastructure.Repositories;

public class RolRepository : IRolRepository
{
    private readonly SecurityDbContext _context;

    public RolRepository(SecurityDbContext context)
    {
        _context = context;
    }

    public async Task<Rol?> GetByIdAsync(Guid id)
    {
        return await _context.Roles
            .FirstOrDefaultAsync(r => r.Id == id);
    }

    public async Task<Rol?> GetByNombreAsync(string nombre)
    {
        return await _context.Roles
            .FirstOrDefaultAsync(r => r.Nombre == nombre);
    }

    public async Task<List<Rol>> GetAllAsync()
    {
        return await _context.Roles
            .Where(r => r.Activo)
            .OrderBy(r => r.Nombre)
            .ToListAsync();
    }

    public async Task<Rol> CreateAsync(Rol rol)
    {
        _context.Roles.Add(rol);
        await _context.SaveChangesAsync();
        return rol;
    }

    public async Task<Rol> UpdateAsync(Rol rol)
    {
        _context.Roles.Update(rol);
        await _context.SaveChangesAsync();
        return rol;
    }
}
