namespace RepApp.Domain.Entities.Autenticacion;

public class Rol
{
    public Guid Id { get; private set; }
    public string Nombre { get; private set; }
    public string Descripcion { get; private set; }
    public bool Activo { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private Rol() 
    {
        Nombre = string.Empty;
        Descripcion = string.Empty;
    }

    public static Rol Crear(Guid id, string nombre, string descripcion)
    {
        if (string.IsNullOrWhiteSpace(nombre))
            throw new ArgumentException("Nombre del rol es requerido", nameof(nombre));

        return new Rol
        {
            Id = id,
            Nombre = nombre,
            Descripcion = descripcion,
            Activo = true,
            CreatedAt = DateTime.UtcNow
        };
    }

    public void Desactivar()
    {
        Activo = false;
    }

    public bool EsTecnico() => Nombre.Equals("Tecnico", StringComparison.OrdinalIgnoreCase);
    public bool EsAdministrador() => Nombre.Equals("Administrador", StringComparison.OrdinalIgnoreCase);
}
