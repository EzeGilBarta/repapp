using RepApp.Application.DTOs.HojaDeRuta;
using RepApp.Application.Interfaces;
using HojaDeRutaEntity = RepApp.Domain.Entities.HojaDeRuta.HojaDeRuta;
using RepApp.Domain.Entities.Autenticacion;

namespace RepApp.Application.UseCases.HojaDeRuta;

public class ObtenerTodasHojasDeRutaUseCase
{
    private readonly IHojaDeRutaRepository _hojaDeRutaRepository;

    public ObtenerTodasHojasDeRutaUseCase(IHojaDeRutaRepository hojaDeRutaRepository)
    {
        _hojaDeRutaRepository = hojaDeRutaRepository;
    }

    public async Task<List<HojaDeRutaDto>> ExecuteAsync(Guid? tecnicoId = null, DateOnly? fechaDesde = null, DateOnly? fechaHasta = null)
    {
        List<HojaDeRutaEntity> hojas;

        if (tecnicoId.HasValue && tecnicoId.Value != Guid.Empty)
        {
            hojas = await _hojaDeRutaRepository.GetByTecnicoIdAsync(tecnicoId.Value, fechaDesde, fechaHasta);
        }
        else
        {
            hojas = await _hojaDeRutaRepository.GetAllAsync(fechaDesde, fechaHasta);
        }

        return hojas.Select(MapToDto).ToList();
    }

    private HojaDeRutaDto MapToDto(HojaDeRutaEntity hojaDeRuta)
    {
        return new HojaDeRutaDto
        {
            Id = hojaDeRuta.Id,
            Fecha = hojaDeRuta.Fecha,
            TecnicoId = hojaDeRuta.TecnicoId,
            Estado = hojaDeRuta.Estado.ToString(),
            CreatedAt = hojaDeRuta.CreatedAt,
            UpdatedAt = hojaDeRuta.UpdatedAt,
            Servicios = hojaDeRuta.Servicios?.Select(s => new HojaDeRutaServicioDto
            {
                Id = s.Id,
                Orden = s.Orden,
                ClienteNombre = s.ClienteNombre,
                ClienteDireccion = s.ClienteDireccion,
                ClienteTelefono = s.ClienteTelefono,
                RangoHorario = s.RangoHorario,
                TipoEquipo = s.TipoEquipo,
                Marca = s.Marca,
                Modelo = s.Modelo,
                EnGarantia = s.EnGarantia,
                DefectoManifestado = s.DefectoManifestado
            }).ToList() ?? new List<HojaDeRutaServicioDto>()
        };
    }
}
