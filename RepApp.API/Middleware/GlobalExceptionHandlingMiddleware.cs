using System.Net;
using System.Text.Json;
using RepApp.Domain.Exceptions;

namespace RepApp.API.Middleware;

/// <summary>
/// Global exception handling middleware that catches all unhandled exceptions
/// and returns standardized error responses
/// </summary>
public class GlobalExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionHandlingMiddleware> _logger;
    private readonly IHostEnvironment _environment;

    public GlobalExceptionHandlingMiddleware(
        RequestDelegate next,
        ILogger<GlobalExceptionHandlingMiddleware> logger,
        IHostEnvironment environment)
    {
        _next = next;
        _logger = logger;
        _environment = environment;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        // Extract user context for logging
        var userId = context.Items["UserId"]?.ToString() ?? "anonymous";
        var operation = $"{context.Request.Method} {context.Request.Path}";
        var timestamp = DateTime.UtcNow;

        // Log error with context
        _logger.LogError(
            exception,
            "Unhandled exception occurred. Timestamp: {Timestamp}, UserId: {UserId}, Operation: {Operation}, Message: {Message}",
            timestamp,
            userId,
            operation,
            exception.Message
        );

        // Determine status code and error response based on exception type
        var (statusCode, errorResponse) = exception switch
        {
            ValidationException validationEx => (
                HttpStatusCode.BadRequest,
                new ErrorResponse
                {
                    Error = "Validation Error",
                    Message = validationEx.Message,
                    Errors = validationEx.Errors,
                    Timestamp = timestamp
                }
            ),
            NotFoundException notFoundEx => (
                HttpStatusCode.NotFound,
                new ErrorResponse
                {
                    Error = "Not Found",
                    Message = notFoundEx.Message,
                    Timestamp = timestamp
                }
            ),
            DomainException domainEx => (
                HttpStatusCode.BadRequest,
                new ErrorResponse
                {
                    Error = "Business Rule Violation",
                    Message = domainEx.Message,
                    Timestamp = timestamp
                }
            ),
            UnauthorizedAccessException => (
                HttpStatusCode.Forbidden,
                new ErrorResponse
                {
                    Error = "Forbidden",
                    Message = "You do not have permission to perform this action.",
                    Timestamp = timestamp
                }
            ),
            _ => (
                HttpStatusCode.InternalServerError,
                new ErrorResponse
                {
                    Error = "Internal Server Error",
                    Message = _environment.IsDevelopment() 
                        ? exception.Message 
                        : "An unexpected error occurred. Please try again later.",
                    Timestamp = timestamp,
                    StackTrace = _environment.IsDevelopment() ? exception.StackTrace : null
                }
            )
        };

        // Set response
        context.Response.ContentType = "application/json";
        context.Response.StatusCode = (int)statusCode;

        var options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = _environment.IsDevelopment()
        };

        await context.Response.WriteAsync(JsonSerializer.Serialize(errorResponse, options));
    }

    /// <summary>
    /// Standardized error response format
    /// </summary>
    private class ErrorResponse
    {
        public string Error { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public Dictionary<string, string[]>? Errors { get; set; }
        public DateTime Timestamp { get; set; }
        public string? StackTrace { get; set; }
    }
}
