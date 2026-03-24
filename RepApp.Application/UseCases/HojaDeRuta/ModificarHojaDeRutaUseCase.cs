using RepApp.Application.DTOs.HojaDeRuta;
using RepApp.Application.Interfaces;
using HojaDeRutaEntity = RepApp.Domain.Entities.HojaDeRuta.HojaDeRuta;
using RepApp.Domain.Entities.Autenticacion;

namespace RepApp.Application.UseCases.HojaDeRuta;

/// <summary>
/// Caso de uso para modificar una HojaDeRuta existente.
/// Permite actualizar datos generales y gestionar servicios (agregar, modificar, eliminar, reordenar).
/// </summary>
public class ModificarHojaDeRutaUseCase
{
    private readonly IHojaDeRutaRepository _hojaDeRutaRepository;
    private readonly IUsuarioRepository _usuarioRepository;

    public ModificarHojaDeRutaUseCase(
        IHojaDeRutaRepository hojaDeRutaRepository,
        IUsuarioRepository usuarioRepository)
    {
        _hojaDeRutaRepository = hojaDeRutaRepository;
        _usuarioRepository = usuarioRepository;
    }

    public async Task<HojaDeRutaDto> ExecuteAsync(Guid hojaDeRutaId, ModificarHojaDeRutaRequest request)
    {
        // Validar que la hoja de ruta existe
        if (hojaDeRutaId == Guid.Empty)
        {
            throw new ArgumentException("El ID de la hoja de ruta es requerido", nameof(hojaDeRutaId));
        }

        var hojaDeRuta = await _hojaDeRutaRepository.GetByIdAsync(hojaDeRutaId);
        if (hojaDeRuta == null)
        {
            throw new ArgumentException("La hoja de ruta especificada no existe", nameof(hojaDeRutaId));
        }

        // 1. Modificar fecha si se proporciona
        if (request.Fecha.HasValue)
        {
            hojaDeRuta.ModificarFecha(request.Fecha.Value);
        }

        // 2. Modificar asignación de técnico si se proporciona
        if (request.TecnicoId.HasValue)
        {
            if (request.TecnicoId.Value == Guid.Empty)
            {
                // Desasignar técnico
                hojaDeRuta.DesasignarTecnico();
            }
            else
            {
                // Validar que el técnico existe (cross-database check)
                var tecnico = await _usuarioRepository.GetByIdAsync(request.TecnicoId.Value);
                if (tecnico == null)
                {
                    throw new ArgumentException("El técnico especificado no existe", nameof(request.TecnicoId));
                }

                if (!tecnico.Activo)
                {
                    throw new ArgumentException("El técnico especificado no está activo", nameof(request.TecnicoId));
                }

                hojaDeRuta.AsignarTecnico(request.TecnicoId.Value);
            }
        }

        // 3. Eliminar servicios (primero para liberar órdenes)
        foreach (var servicioId in request.ServiciosAEliminar)
        {
            hojaDeRuta.EliminarServicio(servicioId);
        }

        // 4. Modificar servicios existentes
        foreach (var modificarServicio in request.ServiciosAModificar)
        {
            var servicio = hojaDeRuta.ObtenerServicio(modificarServicio.Id);
            if (servicio == null)
            {
                throw new ArgumentException($"El servicio con ID {modificarServicio.Id} no existe en esta hoja de ruta");
            }

            servicio.ActualizarDatos(
                clienteNombre: modificarServicio.ClienteNombre,
                clienteDireccion: modificarServicio.ClienteDireccion,
                clienteTelefono: modificarServicio.ClienteTelefono,
                rangoHorario: modificarServicio.RangoHorario,
                tipoEquipo: modificarServicio.TipoEquipo,
                marca: modificarServicio.Marca,
                modelo: modificarServicio.Modelo,
                enGarantia: modificarServicio.EnGarantia,
                defectoManifestado: modificarServicio.DefectoManifestado
            );
        }

        // 5. Agregar nuevos servicios
        foreach (var agregarServicio in request.ServiciosAAgregar)
        {
            ValidarServicio(agregarServicio);

            hojaDeRuta.AgregarServicio(
                agregarServicio.Id,
                agregarServicio.ClienteNombre,
                agregarServicio.ClienteDireccion,
                agregarServicio.ClienteTelefono,
                agregarServicio.RangoHorario,
                agregarServicio.TipoEquipo,
                agregarServicio.Marca,
                agregarServicio.Modelo,
                agregarServicio.EnGarantia,
                agregarServicio.DefectoManifestado
            );
        }

        // 6. Reordenar servicios
        foreach (var reordenar in request.ServiciosAReordenar)
        {
            hojaDeRuta.ReordenarServicio(reordenar.ServicioId, reordenar.NuevoOrden);
        }

        // Validar que la hoja tenga al menos un servicio
        if (hojaDeRuta.Servicios.Count == 0)
        {
            throw new InvalidOperationException("La hoja de ruta debe tener al menos un servicio");
        }

        // Persistir cambios
        var hojaActualizada = await _hojaDeRutaRepository.UpdateAsync(hojaDeRuta);

        // Retornar DTO
        return MapToDto(hojaActualizada);
    }

    private void ValidarServicio(AgregarServicioRequest servicio)
    {
        if (servicio.Id == Guid.Empty)
        {
            throw new ArgumentException("El ID del servicio es requerido");
        }

        if (string.IsNullOrWhiteSpace(servicio.ClienteNombre))
        {
            throw new ArgumentException("El nombre del cliente es requerido para cada servicio");
        }

        if (string.IsNullOrWhiteSpace(servicio.ClienteDireccion))
        {
            throw new ArgumentException("La dirección del cliente es requerida para cada servicio");
        }

        if (string.IsNullOrWhiteSpace(servicio.TipoEquipo))
        {
            throw new ArgumentException("El tipo de equipo es requerido para cada servicio");
        }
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
