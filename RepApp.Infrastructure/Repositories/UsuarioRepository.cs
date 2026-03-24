using Microsoft.EntityFrameworkCore;
using RepApp.Application.Interfaces;
using RepApp.Domain.Entities.HojaDeRuta;
using RepApp.Domain.Entities.Autenticacion;
using RepApp.Domain.Entities.Sistema;
using RepApp.Domain.ValueObjects;
using RepApp.Infrastructure.Data;

namespace RepApp.Infrastructure.Repositories;

public class UsuarioRepository : IUsuarioRepository
{
    private readonly SecurityDbContext _context;

    public UsuarioRepository(SecurityDbContext context)
    {
        _context = context;
    }

    public async Task<Usuario?> GetByIdAsync(Guid id)
    {
        return await _context.Usuarios
            .Include(u => u.Rol)
            .FirstOrDefaultAsync(u => u.Id == id);
    }

    public async Task<Usuario?> GetByEmailAsync(Email email)
    {
        return await _context.Usuarios
            .Include(u => u.Rol)
            .FirstOrDefaultAsync(u => u.Email == email);
    }

    public async Task<List<Usuario>> GetByRolAsync(Guid rolId)
    {
        return await _context.Usuarios
            .Include(u => u.Rol)
            .Where(u => u.RolId == rolId && u.Activo)
            .OrderBy(u => u.Nombre)
            .ThenBy(u => u.Apellido)
            .ToListAsync();
    }

    public async Task<List<Usuario>> GetAllAsync()
    {
        return await _context.Usuarios
            .Include(u => u.Rol)
            .Where(u => u.Activo)
            .OrderBy(u => u.Nombre)
            .ThenBy(u => u.Apellido)
            .ToListAsync();
    }

    public async Task<Usuario> CreateAsync(Usuario usuario)
    {
        _context.Usuarios.Add(usuario);
        await _context.SaveChangesAsync();
        return usuario;
    }

    public async Task<Usuario> UpdateAsync(Usuario usuario)
    {
        _context.Usuarios.Update(usuario);
        await _context.SaveChangesAsync();
        return usuario;
    }

    public async Task DesactivarAsync(Guid id)
    {
        var usuario = await GetByIdAsync(id);
        if (usuario != null)
        {
            usuario.Desactivar();
            await _context.SaveChangesAsync();
        }
    }
}
