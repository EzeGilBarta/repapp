namespace RepApp.Application.DTOs.Autenticacion;

public class RefrescarTokenResponse
{
    public string AccessToken { get; set; } = string.Empty;
    public string RefreshToken { get; set; } = string.Empty;
}
