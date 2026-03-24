using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace RepApp.API.Middleware;

/// <summary>
/// Attribute to enforce role-based authorization on controller actions
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
public class RoleAuthorizationAttribute : Attribute, IAuthorizationFilter
{
    private readonly string[] _allowedRoles;

    public RoleAuthorizationAttribute(params string[] allowedRoles)
    {
        _allowedRoles = allowedRoles ?? throw new ArgumentNullException(nameof(allowedRoles));
    }

    public void OnAuthorization(AuthorizationFilterContext context)
    {
        // Check if user is authenticated
        var roleName = context.HttpContext.Items["RoleName"] as string;
        
        if (string.IsNullOrEmpty(roleName))
        {
            // User not authenticated - should have been caught by JWT middleware
            context.Result = new UnauthorizedObjectResult(new 
            { 
                error = "Unauthorized", 
                message = "Authentication required" 
            });
            return;
        }

        // Check if user's role is in the allowed roles
        if (!_allowedRoles.Any(role => role.Equals(roleName, StringComparison.OrdinalIgnoreCase)))
        {
            context.Result = new ObjectResult(new 
            { 
                error = "Forbidden", 
                message = $"Access denied. Required role: {string.Join(" or ", _allowedRoles)}" 
            })
            {
                StatusCode = 403
            };
        }
    }
}
