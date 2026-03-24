namespace RepApp.Application.DTOs.Usuario;

public class ActualizarUsuarioRequest
{
    public string? Nombre { get; set; }
    public string? Apellido { get; set; }
    public bool? Activo { get; set; }
}
