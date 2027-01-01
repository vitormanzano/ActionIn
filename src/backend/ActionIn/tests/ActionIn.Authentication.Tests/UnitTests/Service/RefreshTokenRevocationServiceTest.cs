using ActionIn.Authentication.Domain.Aggregates;
using ActionIn.Authentication.Domain.Services;
using ActionIn.Authentication.Tests.UnitTests.Infrastructure;
using ActionIn.Core.DomainObjects;

namespace ActionIn.Authentication.Tests.UnitTests.Service;

public class RefreshTokenRevocationServiceTest
{
    private readonly RefreshTokenRepositoryInMemory _repository = new();
    private readonly RefreshTokenRevocationService _service;
    private static readonly string Hash = new('a', RefreshToken.HashLength);
    private static readonly string NewHash = new('b', RefreshToken.HashLength);
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
    private static readonly TimeSpan Lifetime = TimeSpan.FromDays(7);

    private static readonly UserId AccountId = UserId.Create(Guid.NewGuid());

    public RefreshTokenRevocationServiceTest()
    {
        _service = new(_repository);
    }

    private static RefreshToken IssuedToken() => IssuedToken(Hash);
    private static RefreshToken IssuedToken(string hash) => RefreshToken.Issue(hash, AccountId, Now, Lifetime);

    [Fact]
    public async Task RevokeFamilyAsync_ActiveToken_RevokesItAtTheGivenTime()
    {
        RefreshToken token = IssuedToken();
        _repository.Register(token);

        await _service.RevokeFamilyAsync(token.FamilyId, Now);

        Assert.Equal(Now, token.RevokedAt);
    }

    [Fact]
    public async Task RevokeFamilyAsync_RotatedFamily_RevokesActiveTokenAndKeepsRevokedOnes()
    {
        RefreshToken token1 = IssuedToken();
        _repository.Register(token1);

        DateTimeOffset refreshedAt = Now.AddMinutes(5);
        DateTimeOffset loggedOutAt = refreshedAt.AddMinutes(1);

        RefreshToken token2 = token1.Rotate(NewHash, refreshedAt, Lifetime).Value;
        _repository.Register(token2);

        await _service.RevokeFamilyAsync(token2.FamilyId, loggedOutAt);

        Assert.Equal(refreshedAt, token1.RevokedAt);
        Assert.Equal(loggedOutAt, token2.RevokedAt);
    }

    [Fact]
    public async Task RevokeFamilyAsync_DifferentFamily_IsNotRevoked()
    {
        RefreshToken token1 = IssuedToken();
        _repository.Register(token1);

        RefreshToken token2 = IssuedToken(NewHash);
        _repository.Register(token2);

        await _service.RevokeFamilyAsync(token1.FamilyId, Now);

        Assert.Equal(Now, token1.RevokedAt);

        Assert.Null(token2.RevokedAt);
    }

    [Fact]
    public async Task RevokeFamilyAsync_AlreadyRevokedFamily_KeepsTheRevocationTime()
    {
        RefreshToken token = IssuedToken();
        _repository.Register(token);
        _ = token.Revoke(Now);

        await _service.RevokeFamilyAsync(token.FamilyId, Now.AddMinutes(1));

        Assert.Equal(Now, token.RevokedAt);
    }

    [Fact]
    public async Task RevokeFamilyAsync_ExpiredToken_IsAlsoRevoked()
    {
        RefreshToken token = IssuedToken();
        _repository.Register(token);

        await _service.RevokeFamilyAsync(token.FamilyId, token.ExpiresAt);

        Assert.Equal(token.ExpiresAt, token.RevokedAt);
    }

    [Fact]
    public async Task RevokeAllByAccountAsync_SeveralFamilies_RevokesOnlyTheTokensOfTheAccount()
    {
        RefreshToken phone = IssuedToken();
        RefreshToken laptop = IssuedToken(NewHash);
        RefreshToken otherAccount = RefreshToken.Issue(new string('c', RefreshToken.HashLength), UserId.Create(Guid.NewGuid()), Now, Lifetime);
        _repository.Register(phone);
        _repository.Register(laptop);
        _repository.Register(otherAccount);

        await _service.RevokeAllByAccountAsync(AccountId, Now);

        Assert.Equal(Now, phone.RevokedAt);
        Assert.Equal(Now, laptop.RevokedAt);
        Assert.Null(otherAccount.RevokedAt);
    }
}
