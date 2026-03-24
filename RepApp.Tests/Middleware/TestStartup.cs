using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using RepApp.API.Middleware;

namespace RepApp.Tests.Middleware;

public class TestStartup
{
    public TestStartup(IConfiguration configuration)
    {
        Configuration = configuration;
    }

    public IConfiguration Configuration { get; }

    public void ConfigureServices(IServiceCollection services)
    {
        services.AddControllers()
            .AddApplicationPart(typeof(RepApp.API.Controllers.Sistema.HealthController).Assembly);
        services.AddSingleton(Configuration);
    }

    public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
    {
        app.UseRouting();
        
        // Add API version header middleware
        app.UseMiddleware<ApiVersionMiddleware>();
        
        // Add client version validation middleware
        app.UseMiddleware<ClientVersionValidationMiddleware>();
        
        // Add rate limiting middleware
        app.UseMiddleware<RateLimitingMiddleware>();
        
        // Add JWT authentication middleware
        app.UseMiddleware<JwtAuthenticationMiddleware>();
        
        app.UseEndpoints(endpoints =>
        {
            endpoints.MapControllers();
        });
    }
}
