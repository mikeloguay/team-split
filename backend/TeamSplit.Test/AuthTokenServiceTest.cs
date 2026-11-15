using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using TeamSplit.Api;

namespace TeamSplit.Test;

public class AuthTokenServiceTest
{
    private readonly SymmetricSecurityKey _key =
        new(RandomNumberGenerator.GetBytes(64));

    private static ClaimsPrincipal GoogleUser() =>
        new(new ClaimsIdentity(
        [
            new Claim("sub", "google-user-id"),
            new Claim("email", "player@example.com"),
            new Claim("name", "Miki"),
            new Claim("picture", "https://example.com/avatar.png"),
        ], "Google"));

    [Fact]
    public async Task CreateToken_IsValidFor30Days_AndKeepsUserClaims()
    {
        var service = new AuthTokenService(_key);

        var token = service.CreateToken(GoogleUser());
        var result = await new JsonWebTokenHandler().ValidateTokenAsync(token, new TokenValidationParameters
        {
            ValidIssuer = AuthTokenService.Issuer,
            ValidAudience = AuthTokenService.Audience,
            IssuerSigningKey = _key,
            ValidateIssuerSigningKey = true,
        });

        Assert.True(result.IsValid);
        Assert.Equal("google-user-id", result.Claims["sub"]);
        Assert.Equal("Miki", result.Claims["name"]);
        Assert.Equal("player@example.com", result.Claims["email"]);

        var expectedExpiry = DateTime.UtcNow.Add(AuthTokenService.TokenLifetime);
        var expires = ((JsonWebToken)result.SecurityToken).ValidTo;
        Assert.InRange(expires, expectedExpiry.AddMinutes(-1), expectedExpiry.AddMinutes(1));
    }

    [Fact]
    public async Task CreateToken_SignedWithDifferentKey_IsRejected()
    {
        var service = new AuthTokenService(_key);
        var otherKey = new SymmetricSecurityKey(RandomNumberGenerator.GetBytes(64));

        var token = service.CreateToken(GoogleUser());
        var result = await new JsonWebTokenHandler().ValidateTokenAsync(token, new TokenValidationParameters
        {
            ValidIssuer = AuthTokenService.Issuer,
            ValidAudience = AuthTokenService.Audience,
            IssuerSigningKey = otherKey,
            ValidateIssuerSigningKey = true,
        });

        Assert.False(result.IsValid);
    }

    [Fact]
    public void ResolveSigningKey_UsesConfiguredSecret()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["AUTH_SECRET"] = "a-configured-secret",
            })
            .Build();

        var key = AuthTokenService.ResolveSigningKey(configuration, new LoggerFactory().CreateLogger("test"));

        Assert.Equal(Encoding.UTF8.GetBytes("a-configured-secret"), key.Key);
    }
}
