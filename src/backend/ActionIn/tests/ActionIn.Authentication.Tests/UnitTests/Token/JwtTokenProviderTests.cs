using ActionIn.Authentication.AntiCorruption.Jwt;
using ActionIn.Core.DomainObjects;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace ActionIn.Authentication.Tests.UnitTests.Token;

public class JwtTokenProviderTests
{
    private const int ExpirationTimeInMinutes = 5;
    private static readonly DateTimeOffset Now = new(2026, 12, 7, 14, 0, 0, TimeSpan.Zero);

    private readonly FakeTimeProvider _time = new(Now);
    private readonly JwtSettings _settings = new()
    {
        Key = "unit-tests-signing-key-0123456789abcdef",
        Issuer = "ActionIn",
        Audience = "ActionIn",
        ExpirationTimeInMinutes = ExpirationTimeInMinutes
    };

    private JwtTokenProvider CreateProvider() => new(Options.Create(_settings), _time);

    [Fact]
    public void GenerateAccessToken_ExpiresAfterTheConfiguredMinutes()
    {
        var token = CreateProvider().GenerateAccessToken(UserId.Create(Guid.NewGuid()));

        Assert.Equal(Now.AddMinutes(ExpirationTimeInMinutes), token.ExpiresAt);
    }

    [Fact]
    public void GenerateAccessToken_TakesEveryInstantFromTheInjectedClock()
    {
        var token = CreateProvider().GenerateAccessToken(UserId.Create(Guid.NewGuid()));

        var jwt = new JsonWebToken(token.Value);

        Assert.Equal(Now.UtcDateTime, jwt.IssuedAt);
        Assert.Equal(Now.UtcDateTime, jwt.ValidFrom);
        Assert.Equal(Now.AddMinutes(ExpirationTimeInMinutes).UtcDateTime, jwt.ValidTo);
    }

    [Fact]
    public void GenerateAccessToken_AfterTheClockAdvances_UsesTheNewTime()
    {
        var provider = CreateProvider();
        _time.Advance(TimeSpan.FromHours(1));

        var token = provider.GenerateAccessToken(UserId.Create(Guid.NewGuid()));

        Assert.Equal(Now.AddHours(1).AddMinutes(ExpirationTimeInMinutes), token.ExpiresAt);
    }

    [Fact]
    public void GenerateAccessToken_WritesTheUserIdIntoTheSubClaim()
    {
        var userId = UserId.Create(Guid.NewGuid());

        var token = CreateProvider().GenerateAccessToken(userId);

        var jwt = new JsonWebToken(token.Value);
        Assert.Equal(userId.ToString(), jwt.Subject);
    }

    [Fact]
    public void GenerateAccessToken_WritesIssuerAudienceAndAlgorithm()
    {
        var token = CreateProvider().GenerateAccessToken(UserId.Create(Guid.NewGuid()));

        var jwt = new JsonWebToken(token.Value);
        Assert.Equal(_settings.Issuer, jwt.Issuer);
        Assert.Equal(_settings.Audience, Assert.Single(jwt.Audiences));
        Assert.Equal(SecurityAlgorithms.HmacSha256, jwt.Alg);
    }
}
