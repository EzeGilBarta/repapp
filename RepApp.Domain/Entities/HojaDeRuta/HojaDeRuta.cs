namespace RepApp.Domain.Entities.HojaDeRuta;

/// <summary>
/// Aggregate Root: Representa una planificación diaria de trabajo asignada a un técnico.
/// Contiene múltiples servicios (visitas a clientes) que el técnico debe realizar.
/// </summary>
public class HojaDeRuta
{
    public Guid Id { get; private set; }
    public DateTime Fecha { get; private set; }
    public Guid? TecnicoId { get; private set; }
    public EstadoHojaDeRuta Estado { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    // Colección de servicios dentro de esta hoja de ruta
    private readonly List<HojaDeRutaServicio> _servicios = new();
    public IReadOnlyCollection<HojaDeRutaServicio> Servicios => _servicios.AsReadOnly();

    private HojaDeRuta() { }

    /// <summary>
    /// Crea una nueva Hoja de Ruta vacía (sin servicios).
    /// Los servicios se agregan posteriormente mediante AgregarServicio().
    /// </summary>
    public static HojaDeRuta Crear(Guid id, DateTime fecha)
    {
        // Validaciones de dominio
        if (id == Guid.Empty)
            throw new ArgumentException("El ID de la hoja de ruta es requerido", nameof(id));

        if (fecha.Date < DateTime.UtcNow.Date)
            throw new ArgumentException("La fecha debe ser igual o posterior a hoy", nameof(fecha));

        return new HojaDeRuta
        {
            Id = id,
            Fecha = fecha.Date,
            TecnicoId = null,
            Estado = EstadoHojaDeRuta.Pendiente,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
    }

    /// <summary>
    /// Agrega un nuevo servicio a la hoja de ruta.
    /// El orden se asigna automáticamente como el siguiente disponible.
    /// </summary>
    public void AgregarServicio(
        Guid servicioId,
        string clienteNombre,
        string clienteDireccion,
        string? clienteTelefono,
        string? rangoHorario,
        string tipoEquipo,
        string? marca,
        string? modelo,
        bool enGarantia,
        string? defectoManifestado)
    {
        var orden = _servicios.Count + 1;

        var servicio = HojaDeRutaServicio.Crear(
            servicioId,
            Id,
            orden,
            clienteNombre,
            clienteDireccion,
            clienteTelefono,
            rangoHorario,
            tipoEquipo,
            marca,
            modelo,
            enGarantia,
            defectoManifestado
        );

        _servicios.Add(servicio);
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Elimina un servicio de la hoja de ruta y reordena los servicios restantes.
    /// </summary>
    public void EliminarServicio(Guid servicioId)
    {
        var servicio = _servicios.FirstOrDefault(s => s.Id == servicioId);
        if (servicio == null)
            throw new ArgumentException("El servicio especificado no existe en esta hoja de ruta", nameof(servicioId));

        _servicios.Remove(servicio);

        // Reordenar servicios restantes
        for (int i = 0; i < _servicios.Count; i++)
        {
            _servicios[i].CambiarOrden(i + 1);
        }

        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Reordena un servicio dentro de la hoja de ruta.
    /// </summary>
    public void ReordenarServicio(Guid servicioId, int nuevoOrden)
    {
        var servicio = _servicios.FirstOrDefault(s => s.Id == servicioId);
        if (servicio == null)
            throw new ArgumentException("El servicio especificado no existe en esta hoja de ruta", nameof(servicioId));

        if (nuevoOrden < 1 || nuevoOrden > _servicios.Count)
            throw new ArgumentException($"El orden debe estar entre 1 y {_servicios.Count}", nameof(nuevoOrden));

        var ordenActual = servicio.Orden;
        if (ordenActual == nuevoOrden)
            return; // No hay cambio

        // Remover el servicio de su posición actual
        _servicios.Remove(servicio);

        // Insertar en la nueva posición (índice = orden - 1)
        _servicios.Insert(nuevoOrden - 1, servicio);

        // Actualizar el orden de todos los servicios
        for (int i = 0; i < _servicios.Count; i++)
        {
            _servicios[i].CambiarOrden(i + 1);
        }

        UpdatedAt = DateTime.UtcNow;
    }

    public void AsignarTecnico(Guid tecnicoId)
    {
        TecnicoId = tecnicoId;
        Estado = EstadoHojaDeRuta.Asignada;
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Desasigna el técnico de la hoja de ruta y vuelve al estado Pendiente.
    /// </summary>
    public void DesasignarTecnico()
    {
        TecnicoId = null;
        Estado = EstadoHojaDeRuta.Pendiente;
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Modifica la fecha de la hoja de ruta.
    /// </summary>
    public void ModificarFecha(DateTime nuevaFecha)
    {
        if (nuevaFecha.Date < DateTime.UtcNow.Date)
            throw new ArgumentException("La fecha debe ser igual o posterior a hoy", nameof(nuevaFecha));

        Fecha = nuevaFecha.Date;
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Obtiene un servicio específico por su ID.
    /// </summary>
    public HojaDeRutaServicio? ObtenerServicio(Guid servicioId)
    {
        return _servicios.FirstOrDefault(s => s.Id == servicioId);
    }

    public void MarcarDescargada()
    {
        if (Estado != EstadoHojaDeRuta.Asignada)
            throw new InvalidOperationException("Solo hojas asignadas pueden marcarse como descargadas");
        
        Estado = EstadoHojaDeRuta.Descargada;
        UpdatedAt = DateTime.UtcNow;
    }
}

public enum EstadoHojaDeRuta
{
    Pendiente,
    Asignada,
    Descargada,
    Completada
}
