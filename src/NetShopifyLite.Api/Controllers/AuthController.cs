using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NetShopifyLite.Infrastructure.Persistence;
using NetShopifyLite.Infrastructure.Security;

namespace NetShopifyLite.Api.Controllers;

[ApiController]
[Asp.Versioning.ApiVersion(1)]
[Route("api/v{version:apiVersion}/auth")]
public sealed class AuthController(AppDbContext db, IJwtTokenService jwt) : ControllerBase
{
    public sealed record LoginRequest(string Email, string Password);
    public sealed record RefreshRequest(string RefreshToken);
    public sealed record AuthResponse(string AccessToken, string RefreshToken, DateTimeOffset AccessTokenExpiresAt);

    [HttpPost("login")]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request, CancellationToken cancellationToken)
    {
        var user = await db.UserAccounts.SingleOrDefaultAsync(x => x.Email == request.Email.ToLower(), cancellationToken);
        if (user is null)
        {
            return Unauthorized();
        }

        var result = new PasswordHasher<UserAccount>().VerifyHashedPassword(user, user.PasswordHash, request.Password);
        if (result == PasswordVerificationResult.Failed)
        {
            return Unauthorized();
        }

        var tokens = jwt.CreateTokenPair(user);
        db.RefreshTokens.Add(new RefreshToken
        {
            UserAccountId = user.Id,
            TokenHash = jwt.HashRefreshToken(tokens.RefreshToken),
            ExpiresAt = tokens.RefreshTokenExpiresAt
        });
        await db.SaveChangesAsync(cancellationToken);

        return new AuthResponse(tokens.AccessToken, tokens.RefreshToken, tokens.AccessTokenExpiresAt);
    }

    [HttpPost("refresh")]
    public async Task<ActionResult<AuthResponse>> Refresh(RefreshRequest request, CancellationToken cancellationToken)
    {
        var hash = jwt.HashRefreshToken(request.RefreshToken);
        var refresh = await db.RefreshTokens.SingleOrDefaultAsync(x => x.TokenHash == hash, cancellationToken);
        if (refresh is null || refresh.RevokedAt is not null || refresh.ExpiresAt <= DateTimeOffset.UtcNow)
        {
            return Unauthorized();
        }

        refresh.RevokedAt = DateTimeOffset.UtcNow;
        var user = await db.UserAccounts.SingleAsync(x => x.Id == refresh.UserAccountId, cancellationToken);
        var tokens = jwt.CreateTokenPair(user);
        db.RefreshTokens.Add(new RefreshToken
        {
            UserAccountId = user.Id,
            TokenHash = jwt.HashRefreshToken(tokens.RefreshToken),
            ExpiresAt = tokens.RefreshTokenExpiresAt
        });
        await db.SaveChangesAsync(cancellationToken);

        return new AuthResponse(tokens.AccessToken, tokens.RefreshToken, tokens.AccessTokenExpiresAt);
    }
}
