using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using RepApp.Application.Interfaces;

namespace RepApp.Infrastructure.Services;

public class JwtTokenService : IJwtTokenService
{
    private readonly IConfiguration _configuration;
    private readonly string _secretKey;
    private readonly string _issuer;
    private readonly string _audience;

    public JwtTokenService(IConfiguration configuration)
    {
        _configuration = configuration;
        _secretKey = _configuration["Jwt:SecretKey"] 
            ?? throw new InvalidOperationException("JWT SecretKey is not configured");
        _issuer = _configuration["Jwt:Issuer"] ?? "RepApp";
        _audience = _configuration["Jwt:Audience"] ?? "RepApp";
    }

    public string GenerateAccessToken(Guid userId, Guid roleId, string roleName, string email)
    {
        return GenerateToken(userId, roleId, roleName, email, TimeSpan.FromMinutes(15));
    }

    public string GenerateRefreshToken(Guid userId, Guid roleId, string roleName, string email)
    {
        return GenerateToken(userId, roleId, roleName, email, TimeSpan.FromDays(90));
    }

    private string GenerateToken(Guid userId, Guid roleId, string roleName, string email, TimeSpan expiration)
    {
        var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_secretKey));
        var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

        var issuedAt = DateTime.UtcNow;
        var expiresAt = issuedAt.Add(expiration);

        var claims = new[]
        {
            new Claim("userId", userId.ToString()),
            new Claim("roleId", roleId.ToString()),
            new Claim("roleName", roleName),
            new Claim("email", email),
            new Claim(JwtRegisteredClaimNames.Iat, new DateTimeOffset(issuedAt).ToUnixTimeSeconds().ToString(), ClaimValueTypes.Integer64),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        var token = new JwtSecurityToken(
            issuer: _issuer,
            audience: _audience,
            claims: claims,
            notBefore: issuedAt,
            expires: expiresAt,
            signingCredentials: credentials
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
