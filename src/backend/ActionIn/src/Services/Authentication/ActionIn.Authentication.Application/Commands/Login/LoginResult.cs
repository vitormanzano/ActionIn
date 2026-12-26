using ActionIn.Authentication.Application.Token;

namespace ActionIn.Authentication.Application.Commands.Login;

public sealed record LoginResult(AccessToken AccessToken, string RefreshToken, DateTimeOffset RefreshTokenExpiresAt)
{
    public override string ToString() => $"LoginResult {{ {AccessToken}, RefreshToken = [redacted], RefreshTokenExpiresAt = {RefreshTokenExpiresAt:O} }}";
}
