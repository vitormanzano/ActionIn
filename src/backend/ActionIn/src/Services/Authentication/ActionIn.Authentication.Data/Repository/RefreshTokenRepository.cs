using ActionIn.Authentication.Domain.Aggregates;
using ActionIn.Authentication.Domain.Repository;
using ActionIn.Core.Data;

namespace ActionIn.Authentication.Data.Repository;

public class RefreshTokenRepository(AuthenticationContext context) : IRefreshTokenRepository
{
    public IUnitOfWork UnitOfWork => context;

    public void Register(RefreshToken token)
    {
        context.RefreshTokens.Add(token);
    }
}


