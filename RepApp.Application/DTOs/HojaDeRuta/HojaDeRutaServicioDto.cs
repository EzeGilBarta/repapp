namespace RepApp.Application.DTOs.HojaDeRuta;

public class HojaDeRutaServicioDto
{
    public Guid Id { get; set; }
    public int Orden { get; set; }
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
