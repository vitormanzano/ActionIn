using ActionIn.Authentication.Domain.Aggregates;
using ActionIn.Authentication.Domain.Repository;
using ActionIn.Core.Data;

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

}


