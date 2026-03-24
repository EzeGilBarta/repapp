namespace RepApp.Domain.Entities.Autenticacion;

public class RefreshToken
{
    public Guid Id { get; private set; }
    public Guid UsuarioId { get; private set; }
    public string TokenHash { get; private set; }
    public DateTime ExpiresAt { get; private set; }
    public bool Revoked { get; private set; }
    public DateTime CreatedAt { get; private set; }

    // Navigation property
    public Usuario? Usuario { get; private set; }

    private RefreshToken() 
    {
        TokenHash = string.Empty;
    }

    public static RefreshToken Crear(
        Guid id,
        Guid usuarioId,
        string tokenHash,
        DateTime expiresAt)
    {
        if (string.IsNullOrWhiteSpace(tokenHash))
            throw new ArgumentException("Token hash es requerido", nameof(tokenHash));

        if (expiresAt <= DateTime.UtcNow)
            throw new ArgumentException("La fecha de expiración debe ser futura", nameof(expiresAt));

        return new RefreshToken
        {
            Id = id,
            UsuarioId = usuarioId,
            TokenHash = tokenHash,
            ExpiresAt = expiresAt,
            Revoked = false,
            CreatedAt = DateTime.UtcNow
        };
    }

    public void Revocar()
    {
        Revoked = true;
    }

    public bool EstaExpirado() => DateTime.UtcNow >= ExpiresAt;
    public bool EsValido() => !Revoked && !EstaExpirado();
}
