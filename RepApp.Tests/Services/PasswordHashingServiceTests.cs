using RepApp.Infrastructure.Services;
using Xunit;

namespace RepApp.Tests.Services;

public class PasswordHashingServiceTests
{
    private readonly PasswordHashingService _passwordHashingService;

    public PasswordHashingServiceTests()
    {
        _passwordHashingService = new PasswordHashingService();
    }

    [Fact]
    public void Hash_ShouldReturnNonEmptyHash()
    {
        // Arrange
        var password = "TestPassword123!";

        // Act
        var hash = _passwordHashingService.Hash(password);

        // Assert
        Assert.NotNull(hash);
        Assert.NotEmpty(hash);
    }

    [Fact]
    public void Hash_ShouldReturnBcryptFormattedHash()
    {
        // Arrange
        var password = "TestPassword123!";

        // Act
        var hash = _passwordHashingService.Hash(password);

        // Assert
        // Bcrypt hashes start with $2a$, $2b$, or $2y$
        Assert.True(hash.StartsWith("$2a$") || hash.StartsWith("$2b$") || hash.StartsWith("$2y$"));
    }

    [Fact]
    public void Hash_ShouldGenerateDifferentHashesForSamePassword()
    {
        // Arrange
        var password = "TestPassword123!";

        // Act
        var hash1 = _passwordHashingService.Hash(password);
        var hash2 = _passwordHashingService.Hash(password);

        // Assert
        // Bcrypt uses random salt, so hashes should be different
        Assert.NotEqual(hash1, hash2);
    }

    [Fact]
    public void Hash_WithNullPassword_ShouldThrowArgumentException()
    {
        // Act & Assert
        Assert.Throws<ArgumentException>(() => _passwordHashingService.Hash(null!));
    }

    [Fact]
    public void Hash_WithEmptyPassword_ShouldThrowArgumentException()
    {
        // Act & Assert
        Assert.Throws<ArgumentException>(() => _passwordHashingService.Hash(string.Empty));
    }

    [Fact]
    public void Verify_WithCorrectPassword_ShouldReturnTrue()
    {
        // Arrange
        var password = "TestPassword123!";
        var hash = _passwordHashingService.Hash(password);

        // Act
        var result = _passwordHashingService.Verify(password, hash);

        // Assert
        Assert.True(result);
    }

    [Fact]
    public void Verify_WithIncorrectPassword_ShouldReturnFalse()
    {
        // Arrange
        var password = "TestPassword123!";
        var wrongPassword = "WrongPassword456!";
        var hash = _passwordHashingService.Hash(password);

        // Act
        var result = _passwordHashingService.Verify(wrongPassword, hash);

        // Assert
        Assert.False(result);
    }

    [Fact]
    public void Verify_WithNullPassword_ShouldThrowArgumentException()
    {
        // Arrange
        var hash = _passwordHashingService.Hash("TestPassword123!");

        // Act & Assert
        Assert.Throws<ArgumentException>(() => _passwordHashingService.Verify(null!, hash));
    }

    [Fact]
    public void Verify_WithNullHash_ShouldThrowArgumentException()
    {
        // Act & Assert
        Assert.Throws<ArgumentException>(() => _passwordHashingService.Verify("TestPassword123!", null!));
    }

    [Fact]
    public void Verify_WithInvalidHash_ShouldReturnFalse()
    {
        // Arrange
        var password = "TestPassword123!";
        var invalidHash = "invalid-hash-format";

        // Act
        var result = _passwordHashingService.Verify(password, invalidHash);

        // Assert
        Assert.False(result);
    }

    [Fact]
    public void Hash_ShouldUseWorkFactor12()
    {
        // Arrange
        var password = "TestPassword123!";

        // Act
        var hash = _passwordHashingService.Hash(password);

        // Assert
        // Bcrypt hash format: $2a$12$... where 12 is the work factor
        var parts = hash.Split('$');
        Assert.Equal("12", parts[2]);
    }
}
