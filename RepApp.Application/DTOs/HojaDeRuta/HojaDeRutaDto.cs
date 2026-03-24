namespace RepApp.Application.DTOs.HojaDeRuta;

public class HojaDeRutaDto
{
    public Guid Id { get; set; }
    public DateTime Fecha { get; set; }
    public Guid? TecnicoId { get; set; }
    public string Estado { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public List<HojaDeRutaServicioDto> Servicios { get; set; } = new();
}
