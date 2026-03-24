using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace RepApp.Tests.Middleware;

public class ApiVersioningTests
{
    [Fact]
    public async Task HealthEndpoint_ReturnsOkWithVersion()
    {
        // Arrange
        var builder = new WebHostBuilder()
            .UseStartup<TestStartup>();
        
        var server = new TestServer(builder);
        var client = server.CreateClient();

        // Act
        var response = await client.GetAsync("/api/health");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        
        // Check X-API-Version header
        Assert.True(response.Headers.Contains("X-API-Version"));
        var versionHeader = response.Headers.GetValues("X-API-Version").First();
        Assert.Equal("1.0.0", versionHeader);

        // Check response body
        var content = await response.Content.ReadFromJsonAsync<HealthResponse>();
        Assert.NotNull(content);
        Assert.Equal("ok", content.Status);
        Assert.Equal("1.0.0", content.Version);
    }

    [Fact]
    public async Task ApiEndpoint_WithValidClientVersion_ReturnsSuccess()
    {
        // Arrange
        var builder = new WebHostBuilder()
            .UseStartup<TestStartup>();
        
        var server = new TestServer(builder);
        var client = server.CreateClient();
        client.DefaultRequestHeaders.Add("X-Client-Version", "1.0.0");

        // Act
        var response = await client.GetAsync("/api/v1/test");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.Contains("X-API-Version"));
    }

    [Fact]
    public async Task ApiEndpoint_WithObsoleteClientVersion_Returns426()
    {
        // Arrange
        var builder = new WebHostBuilder()
            .UseStartup<TestStartup>();
        
        var server = new TestServer(builder);
        var client = server.CreateClient();
        client.DefaultRequestHeaders.Add("X-Client-Version", "0.9.0");

        // Act
        var response = await client.GetAsync("/api/v1/test");

        // Assert
        Assert.Equal(HttpStatusCode.UpgradeRequired, response.StatusCode);
        
        var content = await response.Content.ReadFromJsonAsync<ErrorResponse>();
        Assert.NotNull(content);
        Assert.Contains("obsolete", content.Error.ToLower());
    }

    [Fact]
    public async Task ApiEndpoint_WithInvalidClientVersionFormat_Returns400()
    {
        // Arrange
        var builder = new WebHostBuilder()
            .UseStartup<TestStartup>();
        
        var server = new TestServer(builder);
        var client = server.CreateClient();
        client.DefaultRequestHeaders.Add("X-Client-Version", "invalid-version");

        // Act
        var response = await client.GetAsync("/api/v1/test");

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        
        var content = await response.Content.ReadFromJsonAsync<ErrorResponse>();
        Assert.NotNull(content);
        Assert.Contains("Invalid X-Client-Version", content.Error);
    }

    [Fact]
    public async Task ApiEndpoint_WithoutClientVersion_AllowsRequest()
    {
        // Arrange
        var builder = new WebHostBuilder()
            .UseStartup<TestStartup>();
        
        var server = new TestServer(builder);
        var client = server.CreateClient();
        // No X-Client-Version header

        // Act
        var response = await client.GetAsync("/api/v1/test");

        // Assert
        // Should allow for backwards compatibility
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task HealthEndpoint_SkipsClientVersionValidation()
    {
        // Arrange
        var builder = new WebHostBuilder()
            .UseStartup<TestStartup>();
        
        var server = new TestServer(builder);
        var client = server.CreateClient();
        client.DefaultRequestHeaders.Add("X-Client-Version", "0.1.0"); // Obsolete version

        // Act
        var response = await client.GetAsync("/api/health");

        // Assert
        // Health endpoint should skip version validation
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private class HealthResponse
    {
        public string Status { get; set; } = string.Empty;
        public string Version { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; }
    }

    private class ErrorResponse
    {
        public string Error { get; set; } = string.Empty;
    }
}
