using HojaDeRutaEntity = RepApp.Domain.Entities.HojaDeRuta.HojaDeRuta;
using RepApp.Domain.Entities.Autenticacion;

namespace RepApp.Application.Interfaces;

public interface IHojaDeRutaRepository
{
    Task<HojaDeRutaEntity?> GetByIdAsync(Guid id);
    Task<List<HojaDeRutaEntity>> GetByTecnicoIdAsync(Guid tecnicoId, DateOnly? fechaDesde = null, DateOnly? fechaHasta = null);
    Task<List<HojaDeRutaEntity>> GetAllAsync(DateOnly? fechaDesde = null, DateOnly? fechaHasta = null);
    Task<HojaDeRutaEntity> CreateAsync(HojaDeRutaEntity hojaDeRuta);
    Task<HojaDeRutaEntity> UpdateAsync(HojaDeRutaEntity hojaDeRuta);
    Task AsignarTecnicoAsync(Guid hojaDeRutaId, Guid tecnicoId);
}
