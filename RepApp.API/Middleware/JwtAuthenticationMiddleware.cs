using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace RepApp.API.Middleware;

public class JwtAuthenticationMiddleware
{
    private readonly RequestDelegate _next;
    private readonly IConfiguration _configuration;
    private readonly ILogger<JwtAuthenticationMiddleware> _logger;

    public JwtAuthenticationMiddleware(
        RequestDelegate next,
        IConfiguration configuration,
        ILogger<JwtAuthenticationMiddleware> logger)
    {
        _next = next;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // Skip authentication for public endpoints
        var path = context.Request.Path.Value?.ToLower() ?? "";
        if (path.Contains("/auth/login") || 
            path.Contains("/auth/refresh") || 
            path.Contains("/auth/logout") ||
            path.Contains("/health") ||
            path.Contains("/swagger") ||
            path == "/api/v1/test") // Allow test endpoint without auth
        {
            await _next(context);
            return;
        }

        // Extract token from Authorization header
        var authHeader = context.Request.Headers["Authorization"].FirstOrDefault();
        if (string.IsNullOrEmpty(authHeader) || !authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            _logger.LogWarning("Missing or invalid Authorization header");
            context.Response.StatusCode = 401;
            await context.Response.WriteAsJsonAsync(new { error = "Unauthorized", message = "Missing or invalid Authorization header" });
            return;
        }

        var token = authHeader.Substring("Bearer ".Length).Trim();

        try
        {
            // Validate token
            var tokenHandler = new JwtSecurityTokenHandler();
            var secretKey = _configuration["Jwt:SecretKey"] 
                ?? throw new InvalidOperationException("JWT SecretKey is not configured");
            var key = Encoding.UTF8.GetBytes(secretKey);

            var validationParameters = new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(key),
                ValidateIssuer = true,
                ValidIssuer = _configuration["Jwt:Issuer"] ?? "RepApp",
                ValidateAudience = true,
                ValidAudience = _configuration["Jwt:Audience"] ?? "RepApp",
                ValidateLifetime = true,
                ClockSkew = TimeSpan.Zero // No tolerance for expiration
            };

            var principal = tokenHandler.ValidateToken(token, validationParameters, out var validatedToken);

            // Extract user claims
            var userId = principal.FindFirst("userId")?.Value;
            var roleId = principal.FindFirst("roleId")?.Value;
            var roleName = principal.FindFirst("roleName")?.Value;
            var email = principal.FindFirst("email")?.Value;

            if (string.IsNullOrEmpty(userId) || string.IsNullOrEmpty(roleId) || string.IsNullOrEmpty(roleName))
            {
                _logger.LogWarning("Token missing required claims");
                context.Response.StatusCode = 401;
                await context.Response.WriteAsJsonAsync(new { error = "Unauthorized", message = "Invalid token claims" });
                return;
            }

            // Attach user info to request context
            context.Items["UserId"] = Guid.Parse(userId);
            context.Items["RoleId"] = Guid.Parse(roleId);
            context.Items["RoleName"] = roleName;
            context.Items["Email"] = email;

            // Also set the User principal for controller access
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, userId),
                new Claim(ClaimTypes.Role, roleName),
                new Claim(ClaimTypes.Email, email ?? ""),
                new Claim("roleId", roleId)
            };
            var identity = new ClaimsIdentity(claims, "jwt");
            context.User = new ClaimsPrincipal(identity);

            _logger.LogInformation("User {UserId} authenticated with role {RoleName}", userId, roleName);

            await _next(context);
        }
        catch (SecurityTokenExpiredException)
        {
            _logger.LogWarning("Token expired");
            context.Response.StatusCode = 401;
            await context.Response.WriteAsJsonAsync(new { error = "Unauthorized", message = "Token expired" });
        }
        catch (SecurityTokenException ex)
        {
            _logger.LogWarning(ex, "Token validation failed");
            context.Response.StatusCode = 401;
            await context.Response.WriteAsJsonAsync(new { error = "Unauthorized", message = "Invalid token" });
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Malformed token");
            context.Response.StatusCode = 401;
            await context.Response.WriteAsJsonAsync(new { error = "Unauthorized", message = "Malformed token" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during authentication");
            context.Response.StatusCode = 500;
            await context.Response.WriteAsJsonAsync(new { error = "Internal Server Error", message = "Authentication error" });
        }
    }
}
