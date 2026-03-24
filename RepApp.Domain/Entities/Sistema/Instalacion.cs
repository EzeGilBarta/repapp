namespace RepApp.Domain.Entities.Sistema;

public class Instalacion
{
    public Guid Id { get; private set; }
    public string NombreEmpresa { get; private set; }
    public string Slug { get; private set; }
    public DateTime FechaInstalacion { get; private set; }
    public bool Activa { get; private set; }

    private Instalacion() 
    {
        NombreEmpresa = string.Empty;
        Slug = string.Empty;
    }

    public static Instalacion Crear(Guid id, string nombreEmpresa, string slug)
    {
        if (string.IsNullOrWhiteSpace(nombreEmpresa))
            throw new ArgumentException("Nombre de empresa es requerido", nameof(nombreEmpresa));
        
        if (string.IsNullOrWhiteSpace(slug))
            throw new ArgumentException("Slug es requerido", nameof(slug));

        return new Instalacion
        {
            Id = id,
            NombreEmpresa = nombreEmpresa,
            Slug = slug,
            FechaInstalacion = DateTime.UtcNow,
            Activa = true
        };
    }

    public void Desactivar()
    {
        Activa = false;
    }
}
