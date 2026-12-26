using ActionIn.Core.DomainObjects;

namespace ActionIn.Authentication.Application.Token;

public interface ITokenProvider
{
    AccessToken GenerateAccessToken(UserId userId);
    RefreshTokenSecret GenerateRefreshToken();
    string HashRefreshToken(string token);
}
