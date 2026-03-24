namespace RepApp.API.Middleware;

/// <summary>
/// Middleware that adds X-API-Version header to all responses
/// </summary>
public class ApiVersionMiddleware
{
    private readonly RequestDelegate _next;
    private const string ApiVersion = "1.0.0";

    public ApiVersionMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // Add X-API-Version header to response
        context.Response.OnStarting(() =>
        {
            context.Response.Headers["X-API-Version"] = ApiVersion;
            return Task.CompletedTask;
        });

        await _next(context);
    }
}
