using ActionIn.Authentication.Application.Token;

namespace ActionIn.Authentication.Application.Dtos;

public sealed record RefreshResponseDto(string AccessToken, string TokenType, int ExpiresIn)
{
    public static RefreshResponseDto From(AccessToken token, DateTimeOffset now) =>
        new(token.Value, "Bearer", (int)(token.ExpiresAt - now).TotalSeconds);
}


