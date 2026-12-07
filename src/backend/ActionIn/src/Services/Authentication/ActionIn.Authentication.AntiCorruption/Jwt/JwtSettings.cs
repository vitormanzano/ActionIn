using System.ComponentModel.DataAnnotations;

namespace ActionIn.Authentication.AntiCorruption.Jwt;

public sealed class JwtSettings
{
    public const string SectionName = "Jwt";

    [Required, MinLength(32)]
    public string Key { get; init; } = string.Empty;

    [Required]
    public string Issuer { get; init; } = string.Empty;

    [Required]
    public string Audience { get; init; } = string.Empty;

    [Range(1, 5)]
    public int ExpirationTimeInMinutes { get; init; }
}

