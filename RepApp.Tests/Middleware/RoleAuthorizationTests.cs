using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using Xunit;

namespace RepApp.Tests.Middleware;

public class RoleAuthorizationTests
{
    private readonly TestServer _server;
    private readonly HttpClient _client;
    private readonly string _secretKey = "ThisIsAVerySecureSecretKeyForTestingPurposesOnly123456";

    public RoleAuthorizationTests()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string>
            {
                ["Jwt:SecretKey"] = _secretKey,
                ["Jwt:Issuer"] = "RepApp",
                ["Jwt:Audience"] = "RepApp",
                ["ApiVersion"] = "1.0.0"
            })
            .Build();

        var webHostBuilder = new WebHostBuilder()
            .UseConfiguration(configuration)
            .UseStartup<TestStartup>();

        _server = new TestServer(webHostBuilder);
        _client = _server.CreateClient();
    }

    [Fact]
    public async Task AdminEndpoint_WithAdminRole_ShouldReturn200()
    {
        // Arrange
        var token = GenerateTokenWithRole("Administrador");
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // Act
        var response = await _client.GetAsync("/api/v1/test/admin-only");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task AdminEndpoint_WithTecnicoRole_ShouldReturn403()
    {
        // Arrange
        var token = GenerateTokenWithRole("Tecnico");
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // Act
        var response = await _client.GetAsync("/api/v1/test/admin-only");

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task TecnicoEndpoint_WithTecnicoRole_ShouldReturn200()
    {
        // Arrange
        var token = GenerateTokenWithRole("Tecnico");
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // Act
        var response = await _client.GetAsync("/api/v1/test/tecnico-only");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task TecnicoEndpoint_WithAdminRole_ShouldReturn403()
    {
        // Arrange
        var token = GenerateTokenWithRole("Administrador");
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // Act
        var response = await _client.GetAsync("/api/v1/test/tecnico-only");

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task ProtectedEndpoint_WithoutAuthentication_ShouldReturn401()
    {
        // Act
        var response = await _client.GetAsync("/api/v1/test/admin-only");

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private string GenerateTokenWithRole(string roleName)
    {
        var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_secretKey));
        var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim("userId", Guid.NewGuid().ToString()),
            new Claim("roleId", Guid.NewGuid().ToString()),
            new Claim("roleName", roleName),
            new Claim("email", "test@example.com"),
            new Claim(JwtRegisteredClaimNames.Iat, DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString()),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        var token = new JwtSecurityToken(
            issuer: "RepApp",
            audience: "RepApp",
            claims: claims,
            notBefore: DateTime.UtcNow,
            expires: DateTime.UtcNow.AddMinutes(15),
            signingCredentials: credentials
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
