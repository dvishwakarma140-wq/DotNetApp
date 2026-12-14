using System.ComponentModel.DataAnnotations;
using System.Text;

namespace MyApp.Application.Auth;

public sealed class JwtSettings
{
    public const string SectionName = "Jwt";

    [Required]
    public string Issuer { get; init; } = string.Empty;

    [Required]
    public string Audience { get; init; } = string.Empty;

    [Required]
    public string SigningKey { get; init; } = string.Empty;

    [Range(1, 1440)]
    public int AccessTokenMinutes { get; init; } = 5;

    [Range(1, 90)]
    public int RefreshTokenDays { get; init; } = 14;

    public bool HasValidSigningKey =>
        !SigningKey.StartsWith("REPLACE_WITH_", StringComparison.Ordinal) &&
        Encoding.UTF8.GetByteCount(SigningKey) >= 32;
}
