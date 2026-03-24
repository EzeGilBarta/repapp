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

    public async Task<List<HojaDeRutaDto>> ExecuteAsync(Guid? tecnicoId = null)
    {
        List<HojaDeRutaEntity> hojas;

        // Support optional tecnicoId filter
        if (tecnicoId.HasValue && tecnicoId.Value != Guid.Empty)
        {
            // Query hojas filtered by tecnicoId
            hojas = await _hojaDeRutaRepository.GetByTecnicoIdAsync(tecnicoId.Value);
        }
        else
        {
            // Query all hojas (for administrators)
            hojas = await _hojaDeRutaRepository.GetAllAsync();
        }

        // Return list as DTOs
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
