using ActionIn.Authentication.Domain.Aggregates;
using ActionIn.Authentication.Domain.Errors;
using ActionIn.Core.DomainObjects;
using ActionIn.Core.Results;

namespace ActionIn.Authentication.Tests.UnitTests.Aggregates;

public class RefreshTokenTests
{
    private static readonly string Hash = new('a', RefreshToken.HashLength);
    private static readonly string NewHash = new('b', RefreshToken.HashLength);
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
    private static readonly TimeSpan Lifetime = TimeSpan.FromDays(7);

    private static readonly UserId AccountId = UserId.Create(Guid.NewGuid());

    private static RefreshToken IssuedToken() => RefreshToken.Issue(Hash, AccountId, Now, Lifetime);

    [Fact]
    public void Issue_ValidData_ExpiresAfterLifetime()
    {
        RefreshToken token = IssuedToken();

        Assert.Equal(Hash, token.Hash);
        Assert.Equal(AccountId, token.AccountId);
        Assert.Equal(Now + Lifetime, token.ExpiresAt);
        Assert.Null(token.RevokedAt);
    }

    [Theory]
    [InlineData("")]
    [InlineData("     ")]
    public void Issue_EmptyHash_ThrowsArgumentException(string hash)
    {
        var exception = Assert.Throws<ArgumentException>(() =>
            RefreshToken.Issue(hash, AccountId, Now, Lifetime));

        Assert.Equal("hash", exception.ParamName);
    }

    [Fact]
    public void Issue_NullHash_ThrowsArgumentNullException()
    {
        var exception = Assert.Throws<ArgumentNullException>(() =>
            RefreshToken.Issue(null!, AccountId, Now, Lifetime));

        Assert.Equal("hash", exception.ParamName);
    }

    [Theory]
    [InlineData(RefreshToken.HashLength - 1)]
    [InlineData(RefreshToken.HashLength + 1)]
    public void Issue_HashWithWrongLength_ThrowsArgumentException(int length)
    {
        string hash = new('a', length);

        ArgumentException exception = Assert.Throws<ArgumentException>(() =>
            RefreshToken.Issue(hash, AccountId, Now, Lifetime));

        Assert.Equal("hash", exception.ParamName);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Issue_InvalidLifetime_ThrowsArgumentOutOfRangeException(int lifetimeSeconds)
    {
        TimeSpan lifetime = TimeSpan.FromSeconds(lifetimeSeconds);

        var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
            RefreshToken.Issue(Hash, AccountId, Now, lifetime));

        Assert.Equal("lifetime", exception.ParamName);
    }

    [Fact]
    public void Issue_TwoCalls_StartDifferentFamilies()
    {
        RefreshToken token1 = IssuedToken();
        RefreshToken token2 = IssuedToken();

        Assert.NotEqual(Guid.Empty, token1.FamilyId);
        Assert.NotEqual(Guid.Empty, token2.FamilyId);
        Assert.NotEqual(token1.FamilyId, token2.FamilyId);
    }

    [Fact]
    public void Rotate_ActiveToken_ReturnsNewRefreshToken()
    {
        RefreshToken token = IssuedToken();
        DateTimeOffset rotatedAt = Now.AddHours(2);

        Result<RefreshToken> result = token.Rotate(NewHash, rotatedAt, Lifetime);

        Assert.True(result.IsSuccess);
        RefreshToken newToken = result.Value;

        Assert.Equal(NewHash, newToken.Hash);
        Assert.Equal(token.AccountId, newToken.AccountId);
        Assert.Equal(token.FamilyId, newToken.FamilyId);
        Assert.Equal(rotatedAt + Lifetime, newToken.ExpiresAt);
        Assert.Null(newToken.RevokedAt);
        Assert.Equal(rotatedAt, token.RevokedAt);
    }

    [Fact]
    public void Rotate_RevokedToken_ReturnsAlreadyRevoked()
    {
        RefreshToken token = IssuedToken();
        DateTimeOffset rotatedAt = Now.AddHours(2);
        _ = token.Rotate(NewHash, rotatedAt, Lifetime);

        Result<RefreshToken> result = token.Rotate(NewHash, rotatedAt.AddHours(1), Lifetime);

        Assert.True(result.IsFailure);
        Assert.Equal(AuthenticationErrors.RefreshToken.AlreadyRevoked.Code, result.Error.Code);
        Assert.Equal(rotatedAt, token.RevokedAt);
    }

    [Fact]
    public void Rotate_ExpiredToken_ReturnsExpired()
    {
        RefreshToken token = IssuedToken();
        DateTimeOffset expirationDate = Now + Lifetime;

        Result<RefreshToken> result = token.Rotate(NewHash, expirationDate, Lifetime);

        Assert.True(result.IsFailure);
        Assert.Equal(AuthenticationErrors.RefreshToken.Expired.Code, result.Error.Code);
        Assert.Null(token.RevokedAt);
    }

    [Fact]
    public void Rotate_RevokedAndExpiredToken_ReturnsAlreadyRevoked()
    {
        RefreshToken token = IssuedToken();
        DateTimeOffset rotatedAt = Now.AddHours(2);
        DateTimeOffset expiresAt = Now + Lifetime;
        _ = token.Rotate(NewHash, rotatedAt, Lifetime);

        Result<RefreshToken> result = token.Rotate(NewHash, expiresAt, Lifetime);

        Assert.True(result.IsFailure);
        Assert.Equal(AuthenticationErrors.RefreshToken.AlreadyRevoked.Code, result.Error.Code);
        Assert.Equal(rotatedAt, token.RevokedAt);
    }

    [Fact]
    public void Revoke_ActiveToken_RecordsRevocationTime()
    {
        RefreshToken token = IssuedToken();

        Result result = token.Revoke(Now);

        Assert.True(result.IsSuccess);
        Assert.Equal(Now, token.RevokedAt);
    }

    [Fact]
    public void Revoke_RevokedToken_ReturnsAlreadyRevokedAndKeepsTheRevokedAt()
    {
        RefreshToken token = IssuedToken();

        _ = token.Revoke(Now);

        Result alreadyRevokedResult = token.Revoke(Now.AddHours(1));

        Assert.True(alreadyRevokedResult.IsFailure);
        Assert.Equal(AuthenticationErrors.RefreshToken.AlreadyRevoked.Code, alreadyRevokedResult.Error.Code);
        Assert.Equal(Now, token.RevokedAt);
    }

    [Fact]
    public void IsActive_IssuedNow_ReturnsTrue()
    {
        RefreshToken token = IssuedToken();

        bool isActive = token.IsActive(Now);

        Assert.True(isActive);
    }

    [Fact]
    public void IsActive_OneTickBeforeExpiration_ReturnsTrue()
    {
        RefreshToken token = IssuedToken();
        DateTimeOffset lastActiveInstant = token.ExpiresAt.AddTicks(-1);

        bool isActive = token.IsActive(lastActiveInstant);

        Assert.True(isActive);
    }

    [Fact]
    public void IsActive_AtExpiration_ReturnsFalse()
    {
        RefreshToken token = IssuedToken();

        bool isActive = token.IsActive(token.ExpiresAt);

        Assert.False(isActive);
    }

    [Fact]
    public void IsActive_RevokedToken_ReturnsFalse()
    {
        RefreshToken token = IssuedToken();

        _ = token.Revoke(Now);

        bool isActive = token.IsActive(Now);

        Assert.False(isActive);
    }
}
