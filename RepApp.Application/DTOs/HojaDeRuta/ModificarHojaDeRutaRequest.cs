namespace RepApp.Application.DTOs.HojaDeRuta;

public class ModificarHojaDeRutaRequest
{
    /// <summary>
    /// Nueva fecha para la hoja de ruta (opcional).
    /// Si es null, no se modifica la fecha.
    /// </summary>
    public DateTime? Fecha { get; set; }

    /// <summary>
    /// ID del técnico a asignar (opcional).
    /// Si es null, no se modifica la asignación.
    /// Si es Guid.Empty, se desasigna el técnico.
    /// </summary>
    public Guid? TecnicoId { get; set; }

    /// <summary>
    /// Servicios a agregar a la hoja de ruta.
    /// </summary>
    public List<AgregarServicioRequest> ServiciosAAgregar { get; set; } = new();

    /// <summary>
    /// Servicios a modificar en la hoja de ruta.
    /// </summary>
    public List<ModificarServicioRequest> ServiciosAModificar { get; set; } = new();

    /// <summary>
    /// IDs de servicios a eliminar de la hoja de ruta.
    /// </summary>
    public List<Guid> ServiciosAEliminar { get; set; } = new();

    /// <summary>
    /// Reordenamientos de servicios.
    /// </summary>
    public List<ReordenarServicioRequest> ServiciosAReordenar { get; set; } = new();
}

public class AgregarServicioRequest
{
    public Guid Id { get; set; }
    public string ClienteNombre { get; set; } = string.Empty;
    public string ClienteDireccion { get; set; } = string.Empty;
    public string? ClienteTelefono { get; set; }
    public string? RangoHorario { get; set; }
    public string TipoEquipo { get; set; } = string.Empty;
    public string? Marca { get; set; }
    public string? Modelo { get; set; }
    public bool EnGarantia { get; set; }
    public string? DefectoManifestado { get; set; }
}

public class ModificarServicioRequest
{
    public Guid Id { get; set; }
    public string? ClienteNombre { get; set; }
    public string? ClienteDireccion { get; set; }
    public string? ClienteTelefono { get; set; }
    public string? RangoHorario { get; set; }
    public string? TipoEquipo { get; set; }
    public string? Marca { get; set; }
    public string? Modelo { get; set; }
    public bool? EnGarantia { get; set; }
    public string? DefectoManifestado { get; set; }
}

public class ReordenarServicioRequest
{
    public Guid ServicioId { get; set; }
    public int NuevoOrden { get; set; }
}
