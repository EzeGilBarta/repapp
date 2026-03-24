using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using RepApp.Infrastructure.Services;

namespace RepApp.Infrastructure.Extensions;

/// <summary>
/// Extension methods for database migrations
/// </summary>
public static class MigrationExtensions
{
    /// <summary>
    /// Executes all pending database migrations on application startup
    /// </summary>
    /// <param name="serviceProvider">The service provider</param>
    /// <returns>A task representing the asynchronous operation</returns>
    public static async Task RunDatabaseMigrationsAsync(this IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<MigrationRunner>>();
        
        try
        {
            logger.LogInformation("Starting automatic database migration execution");
            
            var migrationRunner = scope.ServiceProvider.GetRequiredService<MigrationRunner>();
            await migrationRunner.ExecuteAllMigrationsAsync();
            
            logger.LogInformation("Automatic database migration execution completed successfully");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to execute automatic database migrations");
            throw;
        }
    }
}
