using Microsoft.EntityFrameworkCore;
using RepApp.Application.Interfaces;
using RepApp.Domain.Entities.HojaDeRuta;
using RepApp.Domain.Entities.Autenticacion;
using RepApp.Domain.Entities.Sistema;
using RepApp.Infrastructure.Data;
using RepApp.Infrastructure.Services;

namespace RepApp.Infrastructure.Repositories;

public class HojaDeRutaRepository : IHojaDeRutaRepository
{
    private readonly NegocioDbContext _context;
    private readonly RetryPolicyService _retryPolicy;

    public HojaDeRutaRepository(NegocioDbContext context, RetryPolicyService retryPolicy)
    {
        _context = context;
        _retryPolicy = retryPolicy;
    }

    public async Task<HojaDeRuta?> GetByIdAsync(Guid id)
    {
        return await _retryPolicy.ExecuteWithRetryAsync(
            async () => await _context.HojasDeRuta
                .Include(h => h.Servicios)  // Include private field for services
                .FirstOrDefaultAsync(h => h.Id == id),
            $"GetHojaDeRutaById({id})"
        );
    }

    public async Task<List<HojaDeRuta>> GetByTecnicoIdAsync(Guid tecnicoId, DateOnly? fechaDesde = null, DateOnly? fechaHasta = null)
    {
        return await _retryPolicy.ExecuteWithRetryAsync(
            async () =>
            {
                var query = _context.HojasDeRuta
                    .Include(h => h.Servicios)
                    .Where(h => h.TecnicoId == tecnicoId);

                if (fechaDesde.HasValue)
                {
                    var desde = fechaDesde.Value.ToDateTime(TimeOnly.MinValue);
                    query = query.Where(h => h.Fecha >= desde);
                }

                if (fechaHasta.HasValue)
                {
                    var hasta = fechaHasta.Value.ToDateTime(TimeOnly.MaxValue);
                    query = query.Where(h => h.Fecha <= hasta);
                }

                return await query
                    .OrderByDescending(h => h.Fecha)
                    .ThenByDescending(h => h.CreatedAt)
                    .ToListAsync();
            },
            $"GetHojasDeRutaByTecnico({tecnicoId})"
        );
    }

    public async Task<List<HojaDeRuta>> GetAllAsync(DateOnly? fechaDesde = null, DateOnly? fechaHasta = null)
    {
        return await _retryPolicy.ExecuteWithRetryAsync(
            async () =>
            {
                var query = _context.HojasDeRuta
                    .Include(h => h.Servicios)
                    .AsQueryable();

                if (fechaDesde.HasValue)
                {
                    var desde = fechaDesde.Value.ToDateTime(TimeOnly.MinValue);
                    query = query.Where(h => h.Fecha >= desde);
                }

                if (fechaHasta.HasValue)
                {
                    var hasta = fechaHasta.Value.ToDateTime(TimeOnly.MaxValue);
                    query = query.Where(h => h.Fecha <= hasta);
                }

                return await query
                    .OrderByDescending(h => h.Fecha)
                    .ThenByDescending(h => h.CreatedAt)
                    .ToListAsync();
            },
            "GetAllHojasDeRuta"
        );
    }

    public async Task<HojaDeRuta> CreateAsync(HojaDeRuta hojaDeRuta)
    {
        return await _retryPolicy.ExecuteWithRetryAsync(
            async () =>
            {
                _context.HojasDeRuta.Add(hojaDeRuta);
                await _context.SaveChangesAsync();
                return hojaDeRuta;
            },
            $"CreateHojaDeRuta({hojaDeRuta.Id})"
        );
    }

    public async Task<HojaDeRuta> UpdateAsync(HojaDeRuta hojaDeRuta)
    {
        return await _retryPolicy.ExecuteWithRetryAsync(
            async () =>
            {
                _context.HojasDeRuta.Update(hojaDeRuta);
                await _context.SaveChangesAsync();
                return hojaDeRuta;
            },
            $"UpdateHojaDeRuta({hojaDeRuta.Id})"
        );
    }

    public async Task AsignarTecnicoAsync(Guid hojaDeRutaId, Guid tecnicoId)
    {
        await _retryPolicy.ExecuteWithRetryAsync(
            async () =>
            {
                var hojaDeRuta = await _context.HojasDeRuta
                    .Include(h => h.Servicios)
                    .FirstOrDefaultAsync(h => h.Id == hojaDeRutaId);
                    
                if (hojaDeRuta != null)
                {
                    hojaDeRuta.AsignarTecnico(tecnicoId);
                    await _context.SaveChangesAsync();
                }
            },
            $"AsignarTecnico({hojaDeRutaId}, {tecnicoId})"
        );
    }
}
