using ActionIn.Authentication.Application.Token;

namespace ActionIn.Authentication.Application.Dtos;

public sealed record LoginResponseDto(string AccessToken, string TokenType, int ExpiresIn)
{
    public static LoginResponseDto From(AccessToken token, DateTimeOffset now) =>
        new(token.Value, "Bearer", (int)(token.ExpiresAt - now).TotalSeconds);
}

