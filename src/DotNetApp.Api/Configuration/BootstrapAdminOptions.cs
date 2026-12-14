namespace DotNetApp.Api.Configuration;

public sealed class BootstrapAdminOptions
{
    public const string SectionName = "Auth:BootstrapAdmin";
    public string Email { get; init; } = string.Empty;
    public string DisplayName { get; init; } = "Administrator";
    public string Password { get; init; } = string.Empty;
}
