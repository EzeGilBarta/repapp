using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace RepApp.Tests.Middleware;

public class RateLimitingTests
{
    [Fact]
    public async Task AuthEndpoint_ExceedingRateLimit_ShouldReturn429()
    {
        // Arrange - Create a fresh server for each test to avoid shared state
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string>
            {
                ["Jwt:SecretKey"] = "ThisIsAVerySecureSecretKeyForTestingPurposesOnly123456",
                ["Jwt:Issuer"] = "RepApp",
                ["Jwt:Audience"] = "RepApp",
                ["ApiVersion"] = "1.0.0"
            })
            .Build();

        var webHostBuilder = new WebHostBuilder()
            .UseConfiguration(configuration)
            .UseStartup<TestStartup>();

        var server = new TestServer(webHostBuilder);
        var client = server.CreateClient();

        // Act - Make 6 requests (limit is 5 per minute)
        var responses = new List<HttpResponseMessage>();
        for (int i = 0; i < 6; i++)
        {
            // Use GET to avoid needing request body
            var response = await client.GetAsync("/api/v1/auth/login");
            responses.Add(response);
        }

        // Assert
        // First 5 should not be rate limited (they will return 401 or 405, but not 429)
        for (int i = 0; i < 5; i++)
        {
            Assert.NotEqual(HttpStatusCode.TooManyRequests, responses[i].StatusCode);
        }

        // 6th request should be rate limited
        Assert.Equal(HttpStatusCode.TooManyRequests, responses[5].StatusCode);
        Assert.True(responses[5].Headers.Contains("Retry-After"));
    }

    [Fact]
    public async Task NonAuthEndpoint_ShouldNotBeRateLimited()
    {
        // Arrange
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string>
            {
                ["Jwt:SecretKey"] = "ThisIsAVerySecureSecretKeyForTestingPurposesOnly123456",
                ["Jwt:Issuer"] = "RepApp",
                ["Jwt:Audience"] = "RepApp",
                ["ApiVersion"] = "1.0.0"
            })
            .Build();

        var webHostBuilder = new WebHostBuilder()
            .UseConfiguration(configuration)
            .UseStartup<TestStartup>();

        var server = new TestServer(webHostBuilder);
        var client = server.CreateClient();

        // Act - Make 10 requests to health endpoint
        var responses = new List<HttpResponseMessage>();
        for (int i = 0; i < 10; i++)
        {
            var response = await client.GetAsync("/api/health");
            responses.Add(response);
        }

        // Assert - None should be rate limited
        foreach (var response in responses)
        {
            Assert.NotEqual(HttpStatusCode.TooManyRequests, response.StatusCode);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }
    }

    [Fact]
    public async Task RefreshEndpoint_ShouldBeRateLimited()
    {
        // Arrange
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string>
            {
                ["Jwt:SecretKey"] = "ThisIsAVerySecureSecretKeyForTestingPurposesOnly123456",
                ["Jwt:Issuer"] = "RepApp",
                ["Jwt:Audience"] = "RepApp",
                ["ApiVersion"] = "1.0.0"
            })
            .Build();

        var webHostBuilder = new WebHostBuilder()
            .UseConfiguration(configuration)
            .UseStartup<TestStartup>();

        var server = new TestServer(webHostBuilder);
        var client = server.CreateClient();

        // Act - Make 6 requests
        var responses = new List<HttpResponseMessage>();
        for (int i = 0; i < 6; i++)
        {
            var response = await client.GetAsync("/api/v1/auth/refresh");
            responses.Add(response);
        }

        // Assert - At least one should be rate limited
        var rateLimitedCount = responses.Count(r => r.StatusCode == HttpStatusCode.TooManyRequests);
        Assert.True(rateLimitedCount > 0, "Expected at least one request to be rate limited");
    }
}
