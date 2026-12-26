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

    [Fact]
    public void GenerateRefreshToken_HashIsLowercaseSha256Hex()
    {
        var regexPattern = "^[0-9a-f]{64}$";
        var refreshToken = CreateProvider().GenerateRefreshToken();

        Assert.Matches(regexPattern, refreshToken.Hash);
    }

    [Fact]
    public void GenerateRefreshToken_TokenHas43Characters()
    {
        var refreshToken = CreateProvider().GenerateRefreshToken();

        Assert.Equal(43, refreshToken.Token.Length);
    }

    [Fact]
    public void GenerateRefreshToken_TokenIsBase64Url()
    {
        var regexPattern = "^[A-Za-z0-9_-]+$";
        var refreshToken = CreateProvider().GenerateRefreshToken();

        Assert.Matches(regexPattern, refreshToken.Token);
    }

    [Fact]
    public void GenerateRefreshToken_TwoCalls_ReturnTwoDifferentTokens()
    {
        var provider = CreateProvider();

        var refreshToken1 = provider.GenerateRefreshToken();
        var refreshToken2 = provider.GenerateRefreshToken();

        Assert.NotEqual(refreshToken1.Token, refreshToken2.Token);
    }

    [Fact]
    public void HashRefreshToken_ReturnsTheSameHashFromGenerateRefreshToken()
    {
        var provider = CreateProvider();

        var refreshToken = provider.GenerateRefreshToken();

        var hash = provider.HashRefreshToken(refreshToken.Token);

        Assert.Equal(refreshToken.Hash, hash);
    }

    [Theory]
    [InlineData("", "e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855")]
    [InlineData("abc", "ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad")]
    public void HashRefreshToken_MatchesKnownAnswerVector(string input, string expectedHex)
    {
        var actualHex = CreateProvider().HashRefreshToken(input);

        Assert.Equal(expectedHex, actualHex);
    }
}
