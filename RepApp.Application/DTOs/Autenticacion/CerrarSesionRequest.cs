namespace RepApp.Application.DTOs.Autenticacion;

public class CerrarSesionRequest
{
    public string RefreshToken { get; set; } = string.Empty;
}
