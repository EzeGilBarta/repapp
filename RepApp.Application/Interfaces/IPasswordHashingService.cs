namespace RepApp.Application.Interfaces;

public interface IPasswordHashingService
{
    /// <summary>
    /// Hashes a plain text password using bcrypt with work factor 12
    /// </summary>
    /// <param name="password">Plain text password to hash</param>
    /// <returns>Bcrypt hashed password</returns>
    string Hash(string password);

    /// <summary>
    /// Verifies a plain text password against a bcrypt hash
    /// </summary>
    /// <param name="password">Plain text password to verify</param>
    /// <param name="passwordHash">Bcrypt hash to compare against</param>
    /// <returns>True if password matches hash, false otherwise</returns>
    bool Verify(string password, string passwordHash);
}
