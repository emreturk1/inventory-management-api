using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using InventoryApi.DTOs;
using InventoryApi.Models;
using Microsoft.IdentityModel.Tokens;

namespace InventoryApi.Services;

public class JwtTokenService
{
    public const string Issuer = "InventoryApi";
    public const string Audience = "InventoryApiClients";

    private readonly SymmetricSecurityKey _key;

    public JwtTokenService(SymmetricSecurityKey key)
    {
        _key = key;
    }

    public AuthResponseDto GenerateToken(
        ApplicationUser user,
        IList<string> roles)
    {
        var now = DateTime.UtcNow;
        var expiresAt = now.AddMinutes(60);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id),
            new(JwtRegisteredClaimNames.Email,
                user.Email ?? string.Empty),
            new(JwtRegisteredClaimNames.Jti,
                Guid.NewGuid().ToString()),
            new(JwtRegisteredClaimNames.Iat,
                new DateTimeOffset(now)
                    .ToUnixTimeSeconds().ToString(),
                ClaimValueTypes.Integer64)
        };

        foreach (var role in roles)
        {
            claims.Add(new Claim("role", role));
        }

        var credentials = new SigningCredentials(
            _key,
            SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: Issuer,
            audience: Audience,
            claims: claims,
            notBefore: now,
            expires: expiresAt,
            signingCredentials: credentials);

        return new AuthResponseDto
        {
            AccessToken = new JwtSecurityTokenHandler()
                .WriteToken(token),

            TokenType = "Bearer",
            ExpiresAt = expiresAt,
            Email = user.Email ?? string.Empty,
            Roles = roles
        };
    }
}
