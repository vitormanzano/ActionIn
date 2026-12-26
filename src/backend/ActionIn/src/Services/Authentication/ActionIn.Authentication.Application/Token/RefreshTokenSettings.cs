using System.ComponentModel.DataAnnotations;

namespace ActionIn.Authentication.Application.Token;

public sealed class RefreshTokenSettings
{
    public const string SectionName = "RefreshToken";

    [Range(1, 30)]
    public int LifetimeInDays { get; init; }

    public TimeSpan Lifetime => TimeSpan.FromDays(LifetimeInDays);
}


