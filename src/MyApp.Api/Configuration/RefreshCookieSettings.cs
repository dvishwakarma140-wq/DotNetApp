using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace MyApp.Api.Configuration;

public sealed class RefreshCookieSettings
{
    public const string SectionName = "Authentication:RefreshCookie";

    [Required]
    public string Name { get; init; } = "refreshToken";

    [Required]
    public string Path { get; init; } = "/api/auth";

    public bool HttpOnly { get; init; } = true;

    public bool Secure { get; init; } = true;

    public SameSiteMode SameSite { get; init; } = SameSiteMode.Strict;
}
