using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace NetShopifyLite.Infrastructure.Security;

public interface IJwtTokenService
{
    AuthTokenPair CreateTokenPair(UserAccount user);
    string HashRefreshToken(string token);
}

public sealed record AuthTokenPair(string AccessToken, string RefreshToken, DateTimeOffset AccessTokenExpiresAt, DateTimeOffset RefreshTokenExpiresAt);

public sealed class JwtTokenService(IConfiguration configuration) : IJwtTokenService
{
    public AuthTokenPair CreateTokenPair(UserAccount user)
    {
        var issuer = configuration["Jwt:Issuer"] ?? "NetShopifyLite";
        var audience = configuration["Jwt:Audience"] ?? "NetShopifyLite";
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(configuration["Jwt:Key"] ?? "dev-only-change-me-dev-only-change-me"));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var expiresAt = DateTimeOffset.UtcNow.AddMinutes(30);

        var token = new JwtSecurityToken(
            issuer,
            audience,
            [
                new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
                new Claim(JwtRegisteredClaimNames.Email, user.Email),
                new Claim(ClaimTypes.Role, user.Role)
            ],
            expires: expiresAt.UtcDateTime,
            signingCredentials: credentials);

        var refreshToken = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
        return new AuthTokenPair(new JwtSecurityTokenHandler().WriteToken(token), refreshToken, expiresAt, DateTimeOffset.UtcNow.AddDays(14));
    }

    public string HashRefreshToken(string token)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(token));
        return Convert.ToHexString(bytes);
    }
}
