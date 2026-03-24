using System.IdentityModel.Tokens.Jwt;
using Microsoft.Extensions.Configuration;
using RepApp.Infrastructure.Services;
using Xunit;

namespace RepApp.Tests.Services;

public class JwtTokenServiceTests
{
    private readonly JwtTokenService _jwtTokenService;
    private readonly Guid _testUserId = Guid.NewGuid();
    private readonly Guid _testRoleId = Guid.NewGuid();
    private const string TestRoleName = "Tecnico";
    private const string TestEmail = "test@example.com";

    public JwtTokenServiceTests()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string>
            {
                ["Jwt:SecretKey"] = "test-secret-key-minimum-32-characters-long-for-security",
                ["Jwt:Issuer"] = "RepApp",
                ["Jwt:Audience"] = "RepApp"
            }!)
            .Build();

        _jwtTokenService = new JwtTokenService(configuration);
    }

    [Fact]
    public void GenerateAccessToken_ShouldReturnValidJwtToken()
    {
        // Act
        var token = _jwtTokenService.GenerateAccessToken(_testUserId, _testRoleId, TestRoleName, TestEmail);

        // Assert
        Assert.NotNull(token);
        Assert.NotEmpty(token);

        var handler = new JwtSecurityTokenHandler();
        var jwtToken = handler.ReadJwtToken(token);

        Assert.NotNull(jwtToken);
        Assert.Equal("RepApp", jwtToken.Issuer);
        Assert.Contains("RepApp", jwtToken.Audiences);
    }

    [Fact]
    public void GenerateAccessToken_ShouldIncludeRequiredClaims()
    {
        // Act
        var token = _jwtTokenService.GenerateAccessToken(_testUserId, _testRoleId, TestRoleName, TestEmail);

        // Assert
        var handler = new JwtSecurityTokenHandler();
        var jwtToken = handler.ReadJwtToken(token);

        Assert.Contains(jwtToken.Claims, c => c.Type == "userId" && c.Value == _testUserId.ToString());
        Assert.Contains(jwtToken.Claims, c => c.Type == "roleId" && c.Value == _testRoleId.ToString());
        Assert.Contains(jwtToken.Claims, c => c.Type == "roleName" && c.Value == TestRoleName);
        Assert.Contains(jwtToken.Claims, c => c.Type == "email" && c.Value == TestEmail);
        Assert.Contains(jwtToken.Claims, c => c.Type == "iat");
    }

    [Fact]
    public void GenerateAccessToken_ShouldExpireIn15Minutes()
    {
        // Act
        var token = _jwtTokenService.GenerateAccessToken(_testUserId, _testRoleId, TestRoleName, TestEmail);

        // Assert
        var handler = new JwtSecurityTokenHandler();
        var jwtToken = handler.ReadJwtToken(token);

        var expectedExpiration = DateTime.UtcNow.AddMinutes(15);
        var actualExpiration = jwtToken.ValidTo;

        // Allow 1 minute tolerance for test execution time
        Assert.True(Math.Abs((expectedExpiration - actualExpiration).TotalMinutes) < 1);
    }

    [Fact]
    public void GenerateRefreshToken_ShouldReturnValidJwtToken()
    {
        // Act
        var token = _jwtTokenService.GenerateRefreshToken(_testUserId, _testRoleId, TestRoleName, TestEmail);

        // Assert
        Assert.NotNull(token);
        Assert.NotEmpty(token);

        var handler = new JwtSecurityTokenHandler();
        var jwtToken = handler.ReadJwtToken(token);

        Assert.NotNull(jwtToken);
    }

    [Fact]
    public void GenerateRefreshToken_ShouldExpireIn90Days()
    {
        // Act
        var token = _jwtTokenService.GenerateRefreshToken(_testUserId, _testRoleId, TestRoleName, TestEmail);

        // Assert
        var handler = new JwtSecurityTokenHandler();
        var jwtToken = handler.ReadJwtToken(token);

        var expectedExpiration = DateTime.UtcNow.AddDays(90);
        var actualExpiration = jwtToken.ValidTo;

        // Allow 1 day tolerance for test execution time
        Assert.True(Math.Abs((expectedExpiration - actualExpiration).TotalDays) < 1);
    }

    [Fact]
    public void GenerateAccessToken_AndRefreshToken_ShouldHaveDifferentExpirations()
    {
        // Act
        var accessToken = _jwtTokenService.GenerateAccessToken(_testUserId, _testRoleId, TestRoleName, TestEmail);
        var refreshToken = _jwtTokenService.GenerateRefreshToken(_testUserId, _testRoleId, TestRoleName, TestEmail);

        // Assert
        var handler = new JwtSecurityTokenHandler();
        var accessJwt = handler.ReadJwtToken(accessToken);
        var refreshJwt = handler.ReadJwtToken(refreshToken);

        Assert.True(refreshJwt.ValidTo > accessJwt.ValidTo);
    }
}
