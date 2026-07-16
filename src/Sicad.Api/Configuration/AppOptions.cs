using System.ComponentModel.DataAnnotations;

namespace Sicad.Api.Configuration;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    [Required, MinLength(32)]
    public string Key { get; init; } = string.Empty;

    [Required]
    public string Issuer { get; init; } = "Sicad.Api";

    [Required]
    public string Audience { get; init; } = "Sicad.Web";

    [Range(5, 1440)]
    public int ExpirationMinutes { get; init; } = 60;
}

public sealed class SeedOptions
{
    public const string SectionName = "Seed";
    public string? AdminEmail { get; init; }
    public string? AdminUsername { get; init; }
    public string? AdminPassword { get; init; }
}
