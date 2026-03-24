using RepApp.Domain.ValueObjects;

namespace RepApp.Domain.Entities.Autenticacion;

public class Usuario
{
    public Guid Id { get; private set; }
    public Email Email { get; private set; }
    public string PasswordHash { get; private set; }
    public string Nombre { get; private set; }
    public string Apellido { get; private set; }
    public Guid RolId { get; private set; }
    public bool Activo { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    // Navigation property
    public Rol? Rol { get; private set; }

    private Usuario() 
    {
        Email = ValueObjects.Email.Crear("placeholder@example.com");
        PasswordHash = string.Empty;
        Nombre = string.Empty;
        Apellido = string.Empty;
    }

    public static Usuario Crear(
        Guid id,
        Email email,
        string passwordHash,
        string nombre,
        string apellido,
        Guid rolId)
    {
        if (string.IsNullOrWhiteSpace(nombre))
            throw new ArgumentException("Nombre es requerido", nameof(nombre));
        
        if (string.IsNullOrWhiteSpace(apellido))
            throw new ArgumentException("Apellido es requerido", nameof(apellido));

        return new Usuario
        {
            Id = id,
            Email = email,
            PasswordHash = passwordHash,
            Nombre = nombre,
            Apellido = apellido,
            RolId = rolId,
            Activo = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
    }

    public void Desactivar()
    {
        Activo = false;
        UpdatedAt = DateTime.UtcNow;
    }

    public void ActualizarDatos(string? nombre, string? apellido)
    {
        if (!string.IsNullOrWhiteSpace(nombre))
            Nombre = nombre;
        
        if (!string.IsNullOrWhiteSpace(apellido))
            Apellido = apellido;
        
        UpdatedAt = DateTime.UtcNow;
    }
}
