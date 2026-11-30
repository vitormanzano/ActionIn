using System.ComponentModel.DataAnnotations;

namespace ActionIn.WebApp.Settings;

public sealed class CorsSettings
{
    public const string SectionName = "Cors";
    public const string PolicyName = "ActionInFrontend";

    [Required, MinLength(1)]
    public string[] AllowedOrigins { get; init; } = [];
}


