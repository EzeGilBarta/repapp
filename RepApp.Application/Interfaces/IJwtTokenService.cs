namespace RepApp.Application.Interfaces;

public interface IJwtTokenService
{
    /// <summary>
    /// Generates an Access Token with 15-minute expiration
    /// </summary>
    /// <param name="userId">User's unique identifier</param>
    /// <param name="roleId">Role's unique identifier</param>
    /// <param name="roleName">Role name (e.g., "Técnico", "Administrador")</param>
    /// <param name="email">User's email address</param>
    /// <returns>JWT Access Token string</returns>
    string GenerateAccessToken(Guid userId, Guid roleId, string roleName, string email);

    /// <summary>
    /// Generates a Refresh Token with 90-day expiration
    /// </summary>
    /// <param name="userId">User's unique identifier</param>
    /// <param name="roleId">Role's unique identifier</param>
    /// <param name="roleName">Role name (e.g., "Técnico", "Administrador")</param>
    /// <param name="email">User's email address</param>
    /// <returns>JWT Refresh Token string</returns>
    string GenerateRefreshToken(Guid userId, Guid roleId, string roleName, string email);
}
