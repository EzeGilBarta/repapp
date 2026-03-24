using RepApp.Application.DTOs.HojaDeRuta;
using RepApp.Application.Interfaces;
using HojaDeRutaEntity = RepApp.Domain.Entities.HojaDeRuta.HojaDeRuta;
using RepApp.Domain.Entities.Autenticacion;

namespace RepApp.Application.UseCases.HojaDeRuta;

public class AsignarTecnicoUseCase
{
    private readonly IHojaDeRutaRepository _hojaDeRutaRepository;
    private readonly IUsuarioRepository _usuarioRepository;

    public AsignarTecnicoUseCase(
        IHojaDeRutaRepository hojaDeRutaRepository,
        IUsuarioRepository usuarioRepository)
    {
        _hojaDeRutaRepository = hojaDeRutaRepository;
        _usuarioRepository = usuarioRepository;
    }

    public async Task<HojaDeRutaDto> ExecuteAsync(Guid hojaDeRutaId, AsignarTecnicoRequest request)
    {
        // Validate request
        if (hojaDeRutaId == Guid.Empty)
        {
            throw new ArgumentException("El ID de la hoja de ruta es requerido", nameof(hojaDeRutaId));
        }

        if (request.TecnicoId == Guid.Empty)
        {
            throw new ArgumentException("El ID del técnico es requerido", nameof(request.TecnicoId));
        }

        // Validate técnico exists (cross-database check)
        var tecnico = await _usuarioRepository.GetByIdAsync(request.TecnicoId);
        if (tecnico == null)
        {
            throw new ArgumentException("El técnico especificado no existe", nameof(request.TecnicoId));
        }

        // Validate técnico is active
        if (!tecnico.Activo)
        {
            throw new ArgumentException("El técnico especificado no está activo", nameof(request.TecnicoId));
        }

        // Get HojaDeRuta
        var hojaDeRuta = await _hojaDeRutaRepository.GetByIdAsync(hojaDeRutaId);
        if (hojaDeRuta == null)
        {
            throw new ArgumentException("La hoja de ruta especificada no existe", nameof(hojaDeRutaId));
        }

        // Update HojaDeRuta with tecnicoId and change estado to "asignada"
        hojaDeRuta.AsignarTecnico(request.TecnicoId);
        var updatedHoja = await _hojaDeRutaRepository.UpdateAsync(hojaDeRuta);

        // Return DTO
        return MapToDto(updatedHoja);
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
            Servicios = hojaDeRuta.Servicios.Select(s => new HojaDeRutaServicioDto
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
            }).ToList()
        };
    }
}
