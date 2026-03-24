using RepApp.Application.DTOs.HojaDeRuta;
using RepApp.Application.Interfaces;
using RepApp.Application.Validation;
using HojaDeRutaEntity = RepApp.Domain.Entities.HojaDeRuta.HojaDeRuta;

namespace RepApp.Application.UseCases.HojaDeRuta;

public class CrearHojaDeRutaUseCase
{
    private readonly IHojaDeRutaRepository _hojaDeRutaRepository;

    public CrearHojaDeRutaUseCase(IHojaDeRutaRepository hojaDeRutaRepository)
    {
        _hojaDeRutaRepository = hojaDeRutaRepository;
    }

    public async Task<HojaDeRutaDto> ExecuteAsync(CrearHojaDeRutaRequest request)
    {
        var validator = new ValidationHelper();

        // Validate required fields
        validator.ValidateRequired("id", request.Id, "El ID es requerido");
        validator.ValidateDate("fecha", request.Fecha, 
            date => date.Date >= DateTime.UtcNow.Date, 
            "La fecha debe ser igual o posterior a hoy");
        validator.ValidateNotEmpty("servicios", request.Servicios, 
            "Debe incluir al menos un servicio en la hoja de ruta");

        // Validate each service
        if (request.Servicios != null)
        {
            for (int i = 0; i < request.Servicios.Count; i++)
            {
                var servicio = request.Servicios[i];
                var prefix = $"servicios[{i}]";

                validator.ValidateRequired($"{prefix}.id", servicio.Id, 
                    $"El ID del servicio en la posición {i + 1} es requerido");
                validator.ValidateRequired($"{prefix}.clienteNombre", servicio.ClienteNombre, 
                    $"El nombre del cliente es requerido para el servicio en la posición {i + 1}");
                validator.ValidateRequired($"{prefix}.clienteDireccion", servicio.ClienteDireccion, 
                    $"La dirección del cliente es requerida para el servicio en la posición {i + 1}");
                validator.ValidateRequired($"{prefix}.tipoEquipo", servicio.TipoEquipo, 
                    $"El tipo de equipo es requerido para el servicio en la posición {i + 1}");
            }
        }

        // Throw if there are validation errors
        validator.ThrowIfHasErrors();

        // Create HojaDeRuta entity (accepts UUID from client)
        var hojaDeRuta = HojaDeRutaEntity.Crear(request.Id, request.Fecha);

        // Add services to the hoja de ruta
        foreach (var servicioRequest in request.Servicios)
        {
            hojaDeRuta.AgregarServicio(
                servicioRequest.Id,
                servicioRequest.ClienteNombre,
                servicioRequest.ClienteDireccion,
                servicioRequest.ClienteTelefono,
                servicioRequest.RangoHorario,
                servicioRequest.TipoEquipo,
                servicioRequest.Marca,
                servicioRequest.Modelo,
                servicioRequest.EnGarantia,
                servicioRequest.DefectoManifestado
            );
        }

        // Persist to Negocio database
        var createdHoja = await _hojaDeRutaRepository.CreateAsync(hojaDeRuta);

        // Return DTO
        return MapToDto(createdHoja);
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
