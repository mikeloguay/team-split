using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace TeamSplit.Api;

/// <summary>
/// Issues the long-lived token the API uses for its own sessions, after a Google
/// ID token has been verified. This avoids asking the user to sign in with Google
/// again on every visit (Google ID tokens expire after about an hour).
/// </summary>
public sealed class AuthTokenService(SymmetricSecurityKey signingKey)
{
    public const string AppScheme = "App";
    public const string GoogleScheme = "Google";
    public const string Issuer = "teamsplit-api";
    public const string Audience = "teamsplit";

    public static readonly TimeSpan TokenLifetime = TimeSpan.FromDays(30);

    /// <summary>
    /// Reads the signing key from <c>AUTH_SECRET</c>. When it is missing a random
    /// key is used, which keeps local development working but invalidates
    /// sessions every time the API restarts.
    /// </summary>
    public static SymmetricSecurityKey ResolveSigningKey(IConfiguration configuration, ILogger logger)
    {
        var secret = configuration["AUTH_SECRET"];
        if (!string.IsNullOrWhiteSpace(secret))
            return new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));

        logger.LogWarning(
            "AUTH_SECRET is not configured; using a random signing key. Sessions will end when the API restarts.");

        return new SymmetricSecurityKey(RandomNumberGenerator.GetBytes(64));
    }

    public string CreateToken(ClaimsPrincipal user)
    {
        var claims = new[]
        {
            new Claim("sub", user.FindFirst("sub")?.Value ?? ""),
            new Claim("email", user.FindFirst("email")?.Value ?? ""),
            new Claim("name", user.FindFirst("name")?.Value ?? ""),
            new Claim("picture", user.FindFirst("picture")?.Value ?? ""),
        };

        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = Issuer,
            Audience = Audience,
            Subject = new ClaimsIdentity(claims),
            IssuedAt = DateTime.UtcNow,
            Expires = DateTime.UtcNow.Add(TokenLifetime),
            SigningCredentials = new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256),
        };

        return new JsonWebTokenHandler().CreateToken(descriptor);
    }
}
