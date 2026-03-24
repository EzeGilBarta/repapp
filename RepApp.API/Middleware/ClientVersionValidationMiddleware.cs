namespace RepApp.API.Middleware;

/// <summary>
/// Middleware that validates X-Client-Version header in requests
/// Returns 426 Upgrade Required for obsolete client versions
/// </summary>
public class ClientVersionValidationMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ClientVersionValidationMiddleware> _logger;
    
    // Current API version
    private const string CurrentApiVersion = "1.0.0";
    
    // Minimum supported client version (clients below this version are obsolete)
    private const string MinimumSupportedClientVersion = "1.0.0";

    public ClientVersionValidationMiddleware(
        RequestDelegate next,
        ILogger<ClientVersionValidationMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // Skip validation for health check endpoint
        if (context.Request.Path.StartsWithSegments("/api/health"))
        {
            await _next(context);
            return;
        }

        // Check if X-Client-Version header is present
        if (!context.Request.Headers.TryGetValue("X-Client-Version", out var clientVersionHeader))
        {
            // Allow requests without version header for now (backwards compatibility)
            // In production, you might want to require this header
            _logger.LogWarning("Request received without X-Client-Version header from {RemoteIp}", 
                context.Connection.RemoteIpAddress);
            await _next(context);
            return;
        }

        var clientVersion = clientVersionHeader.ToString();

        // Validate version format (basic semver check)
        if (!IsValidVersionFormat(clientVersion))
        {
            _logger.LogWarning("Invalid X-Client-Version format: {ClientVersion}", clientVersion);
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            context.Response.ContentType = "application/json";
            await context.Response.WriteAsJsonAsync(new
            {
                error = "Invalid X-Client-Version header format. Expected semantic version (e.g., 1.0.0)"
            });
            return;
        }

        // Check if client version is obsolete
        if (IsObsoleteVersion(clientVersion))
        {
            _logger.LogWarning("Obsolete client version detected: {ClientVersion}. Minimum supported: {MinVersion}",
                clientVersion, MinimumSupportedClientVersion);
            
            context.Response.StatusCode = StatusCodes.Status426UpgradeRequired;
            context.Response.ContentType = "application/json";
            await context.Response.WriteAsJsonAsync(new
            {
                error = "Client version is obsolete and no longer supported",
                clientVersion = clientVersion,
                minimumSupportedVersion = MinimumSupportedClientVersion,
                currentApiVersion = CurrentApiVersion,
                message = "Please upgrade your client application to continue using this service"
            });
            return;
        }

        // Version is valid, continue with request
        await _next(context);
    }

    /// <summary>
    /// Validates that the version string follows semantic versioning format (major.minor.patch)
    /// </summary>
    private bool IsValidVersionFormat(string version)
    {
        if (string.IsNullOrWhiteSpace(version))
            return false;

        var parts = version.Split('.');
        if (parts.Length != 3)
            return false;

        return parts.All(part => int.TryParse(part, out _));
    }

    /// <summary>
    /// Checks if the client version is obsolete (below minimum supported version)
    /// </summary>
    private bool IsObsoleteVersion(string clientVersion)
    {
        try
        {
            var client = ParseVersion(clientVersion);
            var minimum = ParseVersion(MinimumSupportedClientVersion);

            // Compare major.minor.patch
            if (client.Major < minimum.Major)
                return true;
            if (client.Major > minimum.Major)
                return false;

            if (client.Minor < minimum.Minor)
                return true;
            if (client.Minor > minimum.Minor)
                return false;

            if (client.Patch < minimum.Patch)
                return true;

            return false;
        }
        catch
        {
            // If parsing fails, consider it obsolete for safety
            return true;
        }
    }

    /// <summary>
    /// Parses a semantic version string into major, minor, and patch components
    /// </summary>
    private (int Major, int Minor, int Patch) ParseVersion(string version)
    {
        var parts = version.Split('.');
        return (
            int.Parse(parts[0]),
            int.Parse(parts[1]),
            int.Parse(parts[2])
        );
    }
}
