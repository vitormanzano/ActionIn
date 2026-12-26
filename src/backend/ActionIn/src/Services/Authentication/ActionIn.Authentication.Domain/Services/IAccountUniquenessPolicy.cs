using ActionIn.Authentication.Domain.Aggregates;
using ActionIn.Core.Results;

namespace ActionIn.Authentication.Domain.Services;

public interface IAccountUniquenessPolicy
{
    Task<Result> VerifyUniquenessAsync(Account account, CancellationToken ct = default);
}


