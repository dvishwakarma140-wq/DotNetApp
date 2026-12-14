using System.ComponentModel.DataAnnotations;

namespace DotNetApp.Application.Configuration;

public sealed class AuthSettings
{
    public const string SectionName = "Auth";
    [Range(1, 60)]
    public int AccessTokenLifetimeMinutes { get; init; } = 5;
    [Range(1, 90)]
    public int RefreshTokenLifetimeDays { get; init; } = 7;
    [Range(1, 20)]
    public int MaximumFailedLogins { get; init; } = 5;
    [Range(1, 1440)]
    public int LockoutMinutes { get; init; } = 15;
}
