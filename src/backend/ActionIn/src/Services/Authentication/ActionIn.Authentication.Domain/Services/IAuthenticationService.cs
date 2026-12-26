using ActionIn.Authentication.Domain.Aggregates;
using ActionIn.Core.Results;

namespace ActionIn.Authentication.Domain.Services;

public interface IAuthenticationService
{
    Task<Result<Account>> RegisterAsync(string username, string email, string password);
}
