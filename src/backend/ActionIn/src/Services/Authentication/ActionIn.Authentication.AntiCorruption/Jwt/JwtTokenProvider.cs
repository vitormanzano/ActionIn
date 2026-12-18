using System.Buffers.Text;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using ActionIn.Authentication.Application.Token;
using ActionIn.Core.DomainObjects;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace ActionIn.Authentication.AntiCorruption.Jwt;

public sealed class JwtTokenProvider(IOptions<JwtSettings> options, TimeProvider timeProvider) : ITokenProvider
{
    private static readonly JsonWebTokenHandler Handler = new();

    private readonly JwtSettings _settings = options.Value;

    public AccessToken GenerateAccessToken(UserId userId)
    {
        var now = timeProvider.GetUtcNow();
        var expiresAt = now.AddMinutes(_settings.ExpirationTimeInMinutes);

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_settings.Key));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(GenerateClaims(userId)),
            IssuedAt = now.UtcDateTime,
            NotBefore = now.UtcDateTime,
            Expires = expiresAt.UtcDateTime,
            Issuer = _settings.Issuer,
            Audience = _settings.Audience,
            SigningCredentials = credentials
        };

        var token = Handler.CreateToken(tokenDescriptor);

        return AccessToken.Create(token, expiresAt);
    }

    public RefreshTokenSecret GenerateRefreshToken()
    {
        var randomBytes = RandomNumberGenerator.GetBytes(32);
        var token = Base64Url.EncodeToString(randomBytes);

        var hash = HashRefreshToken(token);

        return RefreshTokenSecret.Create(token, hash);
    }

    public string HashRefreshToken(string token)
    {
        var bytes = Encoding.UTF8.GetBytes(token);
        var hashBytes = SHA256.HashData(bytes);

        return Convert.ToHexStringLower(hashBytes);
    }
    private static List<Claim> GenerateClaims(UserId userId) =>
    [
        new(JwtRegisteredClaimNames.Sub, userId.ToString()),
    ];
}


