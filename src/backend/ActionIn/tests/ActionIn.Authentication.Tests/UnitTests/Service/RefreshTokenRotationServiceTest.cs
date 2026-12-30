using ActionIn.Authentication.Domain.Aggregates;
using ActionIn.Authentication.Domain.Errors;
using ActionIn.Authentication.Domain.Services;
using ActionIn.Core.DomainObjects;

namespace ActionIn.Authentication.Tests.UnitTests.Service;

public class RefreshTokenRotationServiceTest
{
    private readonly RevocationServiceSpy _revocationService = new();
    private readonly RefreshTokenRotationService _service;

    private static readonly string Hash = new('a', RefreshToken.HashLength);
    private static readonly string NewHash = new('b', RefreshToken.HashLength);
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
    private static readonly TimeSpan Lifetime = TimeSpan.FromDays(7);
    private static readonly UserId AccountId = UserId.Create(Guid.NewGuid());

    private static RefreshToken IssuedToken() => RefreshToken.Issue(Hash, AccountId, Now, Lifetime);

    public RefreshTokenRotationServiceTest()
    {
        _service = new RefreshTokenRotationService(_revocationService);
    }

    [Fact]
    public async Task RotateAsync_ActiveToken_RotatesWithoutRevokingTheFamily()
    {
        RefreshToken token = IssuedToken();

        var result = await _service.RotateAsync(token, NewHash, Now, Lifetime);

        Assert.True(result.IsSuccess);
        Assert.Empty(_revocationService.RevokedFamilies);
    }

    [Fact]
    public async Task RotateAsync_ExpiredToken_FailsWithoutRevokingTheFamily()
    {
        RefreshToken token = IssuedToken();

        var result = await _service.RotateAsync(token, NewHash, token.ExpiresAt, Lifetime);

        Assert.True(result.IsFailure);
        Assert.Equal(AuthenticationErrors.RefreshToken.Expired, result.Error);
        Assert.Empty(_revocationService.RevokedFamilies);
    }

    [Fact]
    public async Task RotateAsync_ReusedToken_FailsAndRevokesTheFamily()
    {
        RefreshToken token = IssuedToken();
        _ = token.Rotate(NewHash, Now, Lifetime);

        var result = await _service.RotateAsync(token, NewHash, Now.AddMinutes(1), Lifetime);

        Assert.True(result.IsFailure);
        Assert.Equal(AuthenticationErrors.RefreshToken.AlreadyRevoked, result.Error);
        Assert.Equal(token.FamilyId, Assert.Single(_revocationService.RevokedFamilies));
    }

    private sealed class RevocationServiceSpy : IRefreshTokenRevocationService
    {
        public List<Guid> RevokedFamilies { get; } = [];

        public Task RevokeFamilyAsync(Guid familyId, DateTimeOffset now, CancellationToken ct = default)
        {
            RevokedFamilies.Add(familyId);
            return Task.CompletedTask;
        }

        public Task RevokeAllByAccountAsync(UserId accountId, DateTimeOffset now, CancellationToken ct = default) =>
            throw new NotSupportedException("A rotation only revokes the family of the token.");
    }
}
