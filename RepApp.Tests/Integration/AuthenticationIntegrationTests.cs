using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using RepApp.Application.DTOs.Autenticacion;
using RepApp.Domain.Entities.Autenticacion;
using RepApp.Infrastructure.Data;
using RepApp.Infrastructure.Services;
using Xunit;

namespace RepApp.Tests.Integration;

public class AuthenticationIntegrationTests : IAsyncLifetime
{
    private TestServer _server = null!;
    private HttpClient _client = null!;
    private SecurityDbContext _securityDbContext = null!;
    private readonly string _testEmail = "test@example.com";
    private readonly string _testPassword = "TestPassword123!";
    private Guid _testUserId;
    private Guid _testRoleId;

    public async Task InitializeAsync()
    {
        // Setup in-memory database for testing
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string>
            {
                ["Jwt:SecretKey"] = "test-secret-key-minimum-32-characters-long-for-security",
                ["Jwt:Issuer"] = "RepApp",
                ["Jwt:Audience"] = "RepApp",
                ["Jwt:AccessTokenExpirationMinutes"] = "15",
                ["Jwt:RefreshTokenExpirationDays"] = "90",
                ["ApiVersion"] = "1.0.0"
            }!)
            .Build();

        var webHostBuilder = new WebHostBuilder()
            .UseConfiguration(configuration)
            .ConfigureServices(services =>
            {
                // Use in-memory database for testing
                services.AddDbContext<SecurityDbContext>(options =>
                {
                    options.UseInMemoryDatabase("TestSecurityDb_" + Guid.NewGuid());
                });

                services.AddDbContext<MasterDbContext>(options =>
                {
                    options.UseInMemoryDatabase("TestMasterDb_" + Guid.NewGuid());
                });

                services.AddDbContext<NegocioDbContext>(options =>
                {
                    options.UseInMemoryDatabase("TestNegocioDb_" + Guid.NewGuid());
                });

                // Register repositories
                services.AddScoped<RepApp.Application.Interfaces.IUsuarioRepository, RepApp.Infrastructure.Repositories.UsuarioRepository>();
                services.AddScoped<RepApp.Application.Interfaces.IRefreshTokenRepository, RepApp.Infrastructure.Repositories.RefreshTokenRepository>();

                // Register services
                services.AddScoped<RepApp.Application.Interfaces.IJwtTokenService, JwtTokenService>();
                services.AddScoped<RepApp.Application.Interfaces.IPasswordHashingService, PasswordHashingService>();

                // Register use cases
                services.AddScoped<RepApp.Application.UseCases.Autenticacion.AutenticarUsuarioUseCase>();
                services.AddScoped<RepApp.Application.UseCases.Autenticacion.RefrescarTokenUseCase>();
                services.AddScoped<RepApp.Application.UseCases.Autenticacion.CerrarSesionUseCase>();

                services.AddControllers();
                services.AddLogging();
            })
            .Configure(app =>
            {
                app.UseRouting();
                app.UseMiddleware<RepApp.API.Middleware.RateLimitingMiddleware>();
                app.UseMiddleware<RepApp.API.Middleware.JwtAuthenticationMiddleware>();
                app.UseEndpoints(endpoints =>
                {
                    endpoints.MapControllers();
                });
            });

        _server = new TestServer(webHostBuilder);
        _client = _server.CreateClient();

        // Get the SecurityDbContext from the test server
        _securityDbContext = _server.Services.GetRequiredService<SecurityDbContext>();

        // Seed test data
        await SeedTestDataAsync();
    }

    public async Task DisposeAsync()
    {
        _client?.Dispose();
        _server?.Dispose();
        if (_securityDbContext != null)
        {
            await _securityDbContext.DisposeAsync();
        }
    }

    private async Task SeedTestDataAsync()
    {
        // Create test role
        _testRoleId = Guid.NewGuid();
        var rol = Rol.Crear(_testRoleId, "Tecnico", "Usuario técnico de campo");
        _securityDbContext.Roles.Add(rol);

        // Create test user with hashed password
        var passwordHashingService = new PasswordHashingService();
        var passwordHash = passwordHashingService.Hash(_testPassword);

        _testUserId = Guid.NewGuid();
        var email = RepApp.Domain.ValueObjects.Email.Crear(_testEmail);
        var usuario = Usuario.Crear(
            _testUserId,
            email,
            passwordHash,
            "Test",
            "User",
            _testRoleId
        );
        _securityDbContext.Usuarios.Add(usuario);

        await _securityDbContext.SaveChangesAsync();
    }

    [Fact]
    public async Task Login_WithValidCredentials_ShouldReturnTokensAndUserInfo()
    {
        // Arrange
        var request = new AutenticarUsuarioRequest
        {
            Email = _testEmail,
            Password = _testPassword
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/v1/auth/login", request);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var content = await response.Content.ReadFromJsonAsync<AutenticarUsuarioResponse>();
        Assert.NotNull(content);
        Assert.NotNull(content.AccessToken);
        Assert.NotNull(content.RefreshToken);
        Assert.NotNull(content.User);
        Assert.Equal(_testUserId, content.User.Id);
        Assert.Equal(_testEmail, content.User.Email);
        Assert.Equal("Tecnico", content.User.Rol);

        // Verify X-API-Version header
        Assert.True(response.Headers.Contains("X-API-Version"));
        Assert.Equal("1.0.0", response.Headers.GetValues("X-API-Version").First());
    }

    [Fact]
    public async Task Login_WithInvalidEmail_ShouldReturn401()
    {
        // Arrange
        var request = new AutenticarUsuarioRequest
        {
            Email = "wrong@example.com",
            Password = _testPassword
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/v1/auth/login", request);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Login_WithInvalidPassword_ShouldReturn401()
    {
        // Arrange
        var request = new AutenticarUsuarioRequest
        {
            Email = _testEmail,
            Password = "WrongPassword123!"
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/v1/auth/login", request);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Login_WithMissingEmail_ShouldReturn400()
    {
        // Arrange
        var request = new AutenticarUsuarioRequest
        {
            Email = "",
            Password = _testPassword
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/v1/auth/login", request);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Login_WithMissingPassword_ShouldReturn400()
    {
        // Arrange
        var request = new AutenticarUsuarioRequest
        {
            Email = _testEmail,
            Password = ""
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/v1/auth/login", request);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task TokenRefresh_WithValidRefreshToken_ShouldReturnNewTokens()
    {
        // Arrange - First login to get tokens
        var loginRequest = new AutenticarUsuarioRequest
        {
            Email = _testEmail,
            Password = _testPassword
        };
        var loginResponse = await _client.PostAsJsonAsync("/api/v1/auth/login", loginRequest);
        var loginContent = await loginResponse.Content.ReadFromJsonAsync<AutenticarUsuarioResponse>();

        // Act - Refresh the token
        var refreshRequest = new RefrescarTokenRequest
        {
            RefreshToken = loginContent!.RefreshToken
        };
        var refreshResponse = await _client.PostAsJsonAsync("/api/v1/auth/refresh", refreshRequest);

        // Assert
        Assert.Equal(HttpStatusCode.OK, refreshResponse.StatusCode);

        var refreshContent = await refreshResponse.Content.ReadFromJsonAsync<RefrescarTokenResponse>();
        Assert.NotNull(refreshContent);
        Assert.NotNull(refreshContent.AccessToken);
        Assert.NotNull(refreshContent.RefreshToken);
        Assert.NotEqual(loginContent.AccessToken, refreshContent.AccessToken);
        Assert.NotEqual(loginContent.RefreshToken, refreshContent.RefreshToken);

        // Verify X-API-Version header
        Assert.True(refreshResponse.Headers.Contains("X-API-Version"));
    }

    [Fact]
    public async Task TokenRefresh_WithInvalidRefreshToken_ShouldReturn401()
    {
        // Arrange
        var refreshRequest = new RefrescarTokenRequest
        {
            RefreshToken = "invalid.refresh.token"
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/v1/auth/refresh", refreshRequest);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task TokenRefresh_WithMissingRefreshToken_ShouldReturn400()
    {
        // Arrange
        var refreshRequest = new RefrescarTokenRequest
        {
            RefreshToken = ""
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/v1/auth/refresh", refreshRequest);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Logout_WithValidRefreshToken_ShouldRevokeToken()
    {
        // Arrange - First login to get tokens
        var loginRequest = new AutenticarUsuarioRequest
        {
            Email = _testEmail,
            Password = _testPassword
        };
        var loginResponse = await _client.PostAsJsonAsync("/api/v1/auth/login", loginRequest);
        var loginContent = await loginResponse.Content.ReadFromJsonAsync<AutenticarUsuarioResponse>();

        // Act - Logout
        var logoutRequest = new CerrarSesionRequest
        {
            RefreshToken = loginContent!.RefreshToken
        };
        var logoutResponse = await _client.PostAsJsonAsync("/api/v1/auth/logout", logoutRequest);

        // Assert
        Assert.Equal(HttpStatusCode.OK, logoutResponse.StatusCode);

        var logoutContent = await logoutResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(logoutContent.GetProperty("success").GetBoolean());

        // Verify X-API-Version header
        Assert.True(logoutResponse.Headers.Contains("X-API-Version"));

        // Try to use the revoked refresh token - should fail
        var refreshRequest = new RefrescarTokenRequest
        {
            RefreshToken = loginContent.RefreshToken
        };
        var refreshResponse = await _client.PostAsJsonAsync("/api/v1/auth/refresh", refreshRequest);
        Assert.Equal(HttpStatusCode.Unauthorized, refreshResponse.StatusCode);
    }

    [Fact]
    public async Task Logout_WithMissingRefreshToken_ShouldReturn400()
    {
        // Arrange
        var logoutRequest = new CerrarSesionRequest
        {
            RefreshToken = ""
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/v1/auth/logout", logoutRequest);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task CompleteAuthenticationFlow_ShouldWorkEndToEnd()
    {
        // Step 1: Login
        var loginRequest = new AutenticarUsuarioRequest
        {
            Email = _testEmail,
            Password = _testPassword
        };
        var loginResponse = await _client.PostAsJsonAsync("/api/v1/auth/login", loginRequest);
        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);
        var loginContent = await loginResponse.Content.ReadFromJsonAsync<AutenticarUsuarioResponse>();
        Assert.NotNull(loginContent);

        // Step 2: Refresh token
        var refreshRequest = new RefrescarTokenRequest
        {
            RefreshToken = loginContent.RefreshToken
        };
        var refreshResponse = await _client.PostAsJsonAsync("/api/v1/auth/refresh", refreshRequest);
        Assert.Equal(HttpStatusCode.OK, refreshResponse.StatusCode);
        var refreshContent = await refreshResponse.Content.ReadFromJsonAsync<RefrescarTokenResponse>();
        Assert.NotNull(refreshContent);

        // Step 3: Logout with new refresh token
        var logoutRequest = new CerrarSesionRequest
        {
            RefreshToken = refreshContent.RefreshToken
        };
        var logoutResponse = await _client.PostAsJsonAsync("/api/v1/auth/logout", logoutRequest);
        Assert.Equal(HttpStatusCode.OK, logoutResponse.StatusCode);

        // Step 4: Verify token is revoked
        var finalRefreshRequest = new RefrescarTokenRequest
        {
            RefreshToken = refreshContent.RefreshToken
        };
        var finalRefreshResponse = await _client.PostAsJsonAsync("/api/v1/auth/refresh", finalRefreshRequest);
        Assert.Equal(HttpStatusCode.Unauthorized, finalRefreshResponse.StatusCode);
    }
}
