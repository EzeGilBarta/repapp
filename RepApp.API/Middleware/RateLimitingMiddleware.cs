using System.Collections.Concurrent;

namespace RepApp.API.Middleware;

public class RateLimitingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<RateLimitingMiddleware> _logger;
    
    // Store request counts per IP address
    // Key: IP address, Value: List of request timestamps
    private static readonly ConcurrentDictionary<string, List<DateTime>> _requestLog = new();
    
    // Configuration
    private const int MaxRequestsPerMinute = 5;
    private static readonly TimeSpan TimeWindow = TimeSpan.FromMinutes(1);

    public RateLimitingMiddleware(
        RequestDelegate next,
        ILogger<RateLimitingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // Only apply rate limiting to auth endpoints
        var path = context.Request.Path.Value?.ToLower() ?? "";
        if (!path.Contains("/auth/login") && !path.Contains("/auth/refresh"))
        {
            await _next(context);
            return;
        }

        // Get client IP address
        var ipAddress = GetClientIpAddress(context);
        
        // Clean up old entries periodically
        CleanupOldEntries();

        // Get or create request log for this IP
        var requestTimestamps = _requestLog.GetOrAdd(ipAddress, _ => new List<DateTime>());

        bool rateLimitExceeded = false;
        
        lock (requestTimestamps)
        {
            // Remove timestamps outside the time window
            var cutoffTime = DateTime.UtcNow.Subtract(TimeWindow);
            requestTimestamps.RemoveAll(timestamp => timestamp < cutoffTime);

            // Check if rate limit exceeded
            if (requestTimestamps.Count >= MaxRequestsPerMinute)
            {
                rateLimitExceeded = true;
            }
            else
            {
                // Add current request timestamp
                requestTimestamps.Add(DateTime.UtcNow);
            }
        }

        if (rateLimitExceeded)
        {
            _logger.LogWarning("Rate limit exceeded for IP {IpAddress} on path {Path}", ipAddress, path);
            
            context.Response.StatusCode = 429;
            context.Response.Headers["Retry-After"] = "60";
            await context.Response.WriteAsJsonAsync(new 
            { 
                error = "Too Many Requests", 
                message = $"Rate limit exceeded. Maximum {MaxRequestsPerMinute} requests per minute allowed.",
                retryAfter = 60
            });
            return;
        }

        await _next(context);
    }

    private string GetClientIpAddress(HttpContext context)
    {
        // Try to get real IP from X-Forwarded-For header (for proxies/load balancers)
        var forwardedFor = context.Request.Headers["X-Forwarded-For"].FirstOrDefault();
        if (!string.IsNullOrEmpty(forwardedFor))
        {
            // X-Forwarded-For can contain multiple IPs, take the first one
            var ips = forwardedFor.Split(',', StringSplitOptions.RemoveEmptyEntries);
            if (ips.Length > 0)
            {
                return ips[0].Trim();
            }
        }

        // Fallback to RemoteIpAddress
        return context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
    }

    private void CleanupOldEntries()
    {
        // Periodically clean up old entries to prevent memory leaks
        // This is a simple implementation - in production, consider using a distributed cache
        var cutoffTime = DateTime.UtcNow.Subtract(TimeWindow.Add(TimeSpan.FromMinutes(5)));
        
        foreach (var kvp in _requestLog)
        {
            lock (kvp.Value)
            {
                kvp.Value.RemoveAll(timestamp => timestamp < cutoffTime);
                
                // Remove empty entries
                if (kvp.Value.Count == 0)
                {
                    _requestLog.TryRemove(kvp.Key, out _);
                }
            }
        }
    }
}
