namespace RepApp.Domain.Entities.HojaDeRuta;

/// <summary>
/// Representa un servicio individual (visita a cliente) dentro de una Hoja de Ruta.
/// Esta es una entidad hija del agregado HojaDeRuta.
/// </summary>
public class HojaDeRutaServicio
{
    public Guid Id { get; private set; }
    public Guid HojaDeRutaId { get; private set; }
    public int Orden { get; private set; }
    public string ClienteNombre { get; private set; }
    public string ClienteDireccion { get; private set; }
    public string? ClienteTelefono { get; private set; }
    public string? RangoHorario { get; private set; }
    public string TipoEquipo { get; private set; }
    public string? Marca { get; private set; }
    public string? Modelo { get; private set; }
    public bool EnGarantia { get; private set; }
    public string? DefectoManifestado { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    // Navigation property
    public HojaDeRuta HojaDeRuta { get; private set; } = null!;

    private HojaDeRutaServicio()
    {
        ClienteNombre = string.Empty;
        ClienteDireccion = string.Empty;
        TipoEquipo = string.Empty;
    }

    public static HojaDeRutaServicio Crear(
        Guid id,
        Guid hojaDeRutaId,
        int orden,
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
        // Validaciones de dominio
        if (id == Guid.Empty)
            throw new ArgumentException("El ID del servicio es requerido", nameof(id));

        if (hojaDeRutaId == Guid.Empty)
            throw new ArgumentException("El ID de la hoja de ruta es requerido", nameof(hojaDeRutaId));

        if (orden < 1)
            throw new ArgumentException("El orden debe ser mayor a 0", nameof(orden));

        if (string.IsNullOrWhiteSpace(clienteNombre))
            throw new ArgumentException("Nombre del cliente es requerido", nameof(clienteNombre));

        if (string.IsNullOrWhiteSpace(clienteDireccion))
            throw new ArgumentException("Dirección del cliente es requerida", nameof(clienteDireccion));

        if (string.IsNullOrWhiteSpace(tipoEquipo))
            throw new ArgumentException("Tipo de equipo es requerido", nameof(tipoEquipo));

        return new HojaDeRutaServicio
        {
            Id = id,
            HojaDeRutaId = hojaDeRutaId,
            Orden = orden,
            ClienteNombre = clienteNombre,
            ClienteDireccion = clienteDireccion,
            ClienteTelefono = clienteTelefono,
            RangoHorario = rangoHorario,
            TipoEquipo = tipoEquipo,
            Marca = marca,
            Modelo = modelo,
            EnGarantia = enGarantia,
            DefectoManifestado = defectoManifestado,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
    }

    public void ActualizarDatos(
        string? clienteNombre = null,
        string? clienteDireccion = null,
        string? clienteTelefono = null,
        string? rangoHorario = null,
        string? tipoEquipo = null,
        string? marca = null,
        string? modelo = null,
        bool? enGarantia = null,
        string? defectoManifestado = null)
    {
        if (!string.IsNullOrWhiteSpace(clienteNombre))
            ClienteNombre = clienteNombre;

        if (!string.IsNullOrWhiteSpace(clienteDireccion))
            ClienteDireccion = clienteDireccion;

        if (clienteTelefono != null)
            ClienteTelefono = clienteTelefono;

        if (rangoHorario != null)
            RangoHorario = rangoHorario;

        if (!string.IsNullOrWhiteSpace(tipoEquipo))
            TipoEquipo = tipoEquipo;

        if (marca != null)
            Marca = marca;

        if (modelo != null)
            Modelo = modelo;

        if (enGarantia.HasValue)
            EnGarantia = enGarantia.Value;

        if (defectoManifestado != null)
            DefectoManifestado = defectoManifestado;

        UpdatedAt = DateTime.UtcNow;
    }

    public void CambiarOrden(int nuevoOrden)
    {
        if (nuevoOrden < 1)
            throw new ArgumentException("El orden debe ser mayor a 0", nameof(nuevoOrden));

        Orden = nuevoOrden;
        UpdatedAt = DateTime.UtcNow;
    }
}
