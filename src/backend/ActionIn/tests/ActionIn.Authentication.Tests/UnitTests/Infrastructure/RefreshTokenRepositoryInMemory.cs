using ActionIn.Authentication.Domain.Aggregates;
using ActionIn.Authentication.Domain.Repository;
using ActionIn.Core.Data;
using ActionIn.Core.DomainObjects;

namespace ActionIn.Authentication.Tests.UnitTests.Infrastructure;

public class RefreshTokenRepositoryInMemory(IUnitOfWork? unitOfWork = null) : IRefreshTokenRepository
{
    private readonly List<RefreshToken> _refreshTokens = [];
    public IReadOnlyList<RefreshToken> RefreshTokens => _refreshTokens.AsReadOnly();

    public IUnitOfWork UnitOfWork { get; } = unitOfWork ?? new FakeUnitOfWork();

    public void Register(RefreshToken refreshToken)
    {
        _refreshTokens.Add(refreshToken);
    }

    public async Task<RefreshToken?> GetByHashAsync(string hash, CancellationToken ct = default)
    {
        return _refreshTokens.FirstOrDefault(r => r.Hash == hash);
    }
    public async Task<IReadOnlyList<RefreshToken>> GetUnrevokedByFamilyAsync(Guid familyId, CancellationToken ct = default)
    {
        return _refreshTokens
            .Where(r => r.FamilyId == familyId && r.RevokedAt == null)
            .ToList();
    }

    public async Task<IReadOnlyList<RefreshToken>> GetUnrevokedByAccountAsync(UserId accountId, CancellationToken ct = default)
    {
        return _refreshTokens
            .Where(r => r.AccountId == accountId && r.RevokedAt == null)
            .ToList();
    }
}


