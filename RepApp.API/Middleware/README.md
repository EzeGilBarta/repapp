# Middleware Documentation

This directory contains custom middleware components for the RepApp API.

## GlobalExceptionHandlingMiddleware

Catches all unhandled exceptions and returns standardized error responses.

### Features

- **Standardized Error Format**: All errors return a consistent JSON structure
- **Context Logging**: Logs errors with timestamp, userId, operation, and stack trace
- **Exception Type Mapping**: Different exception types map to appropriate HTTP status codes
- **Development Mode**: Shows detailed error information in development environment

### Error Response Format

```json
{
  "error": "Error Type",
  "message": "Error message",
  "errors": {
    "field1": ["error1", "error2"],
    "field2": ["error3"]
  },
  "timestamp": "2024-01-15T10:30:00Z",
  "stackTrace": "..." // Only in development
}
```

### Exception Mapping

| Exception Type | HTTP Status | Error Type |
|---------------|-------------|------------|
| `ValidationException` | 400 Bad Request | Validation Error |
| `DomainException` | 400 Bad Request | Business Rule Violation |
| `NotFoundException` | 404 Not Found | Not Found |
| `UnauthorizedAccessException` | 403 Forbidden | Forbidden |
| Other exceptions | 500 Internal Server Error | Internal Server Error |

### Usage

The middleware is registered first in the pipeline in `Program.cs`:

```csharp
app.UseMiddleware<GlobalExceptionHandlingMiddleware>();
```

## JwtAuthenticationMiddleware

Validates JWT tokens and attaches user information to the request context.

### Features

- Validates Access Token from Authorization header
- Extracts user claims (userId, roleId, roleName, email)
- Attaches user info to HttpContext.Items
- Skips authentication for public endpoints

## RateLimitingMiddleware

Limits authentication endpoint requests to prevent brute force attacks.

### Features

- Limits to 5 requests per minute per IP address
- Only applies to `/auth/login` and `/auth/refresh` endpoints
- Returns 429 Too Many Requests when limit exceeded
- Automatic cleanup of old entries

## Validation Helper

The `ValidationHelper` class in `RepApp.Application.Validation` provides a fluent API for collecting validation errors:

```csharp
var validator = new ValidationHelper();

validator.ValidateRequired("email", email);
validator.ValidateDate("fecha", fecha, 
    date => date >= DateTime.UtcNow.Date, 
    "Date must be today or later");

validator.ThrowIfHasErrors(); // Throws ValidationException if any errors
```

## Retry Policy Service

The `RetryPolicyService` in `RepApp.Infrastructure.Services` implements retry logic with exponential backoff for transient database failures.

### Features

- Maximum 3 retry attempts
- Exponential backoff: 100ms, 200ms, 400ms (max 5s)
- Detects transient exceptions (connection errors, timeouts)
- Logs retry attempts and failures

### Usage

```csharp
public class MyRepository
{
    private readonly RetryPolicyService _retryPolicy;
    
    public async Task<Entity> GetByIdAsync(Guid id)
    {
        return await _retryPolicy.ExecuteWithRetryAsync(
            async () => await _context.Entities.FindAsync(id),
            $"GetEntityById({id})"
        );
    }
}
```

### Transient Exceptions

The following exceptions are considered transient and will be retried:

- `NpgsqlException` with transient flag or connection/timeout messages
- `TimeoutException`
- `IOException` (network issues)

## Domain Exceptions

Custom exception types in `RepApp.Domain.Exceptions`:

### DomainException

Base exception for domain-level business rule violations.

```csharp
throw new DomainException("Business rule violated");
```

### ValidationException

Exception for validation errors with field-specific messages.

```csharp
var errors = new Dictionary<string, string[]>
{
    { "email", new[] { "Email is required" } },
    { "password", new[] { "Password must be at least 8 characters" } }
};
throw new ValidationException(errors);
```

### NotFoundException

Exception for when a requested entity is not found.

```csharp
throw new NotFoundException("Usuario", userId);
```
