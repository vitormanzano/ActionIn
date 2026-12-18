using ActionIn.Authentication.Application.Token;

namespace ActionIn.Authentication.Application.Commands.Refresh;

public sealed record RefreshResult(AccessToken AccessToken, string RefreshToken, DateTimeOffset RefreshTokenExpiresAt)
{
    public override string ToString() => $"RefreshResult {{ {AccessToken}, RefreshToken = [redacted], RefreshTokenExpiresAt = {RefreshTokenExpiresAt:O} }}";
}


