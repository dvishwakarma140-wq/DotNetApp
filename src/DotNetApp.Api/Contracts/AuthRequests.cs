using System.ComponentModel.DataAnnotations;

namespace DotNetApp.Api.Contracts;

public sealed class LoginRequest
{
    [Required, EmailAddress, StringLength(320)]
    public string Email { get; init; } = string.Empty;

    [Required, StringLength(128, MinimumLength = 12)]
    public string Password { get; init; } = string.Empty;
}

public sealed class RegisterRequest
{
    [Required, EmailAddress, StringLength(320)]
    public string Email { get; init; } = string.Empty;

    [Required, StringLength(200, MinimumLength = 1)]
    public string DisplayName { get; init; } = string.Empty;

    [Required, StringLength(128, MinimumLength = 12)]
    public string Password { get; init; } = string.Empty;
}

public sealed class RefreshRequest
{
    [Required, StringLength(256, MinimumLength = 80)]
    public string RefreshToken { get; init; } = string.Empty;
}

public sealed class CreateUserRequest
{
    [Required, EmailAddress, StringLength(320)]
    public string Email { get; init; } = string.Empty;

    [Required, StringLength(200, MinimumLength = 1)]
    public string DisplayName { get; init; } = string.Empty;

    [Required, StringLength(128, MinimumLength = 12)]
    public string Password { get; init; } = string.Empty;

    public bool IsAdmin { get; init; }
}

public sealed class UpdateUserRequest
{
    [Required, EmailAddress, StringLength(320)]
    public string Email { get; init; } = string.Empty;

    [Required, StringLength(200, MinimumLength = 1)]
    public string DisplayName { get; init; } = string.Empty;

    [StringLength(128, MinimumLength = 12)]
    public string? Password { get; init; }

    public bool IsAdmin { get; init; }
}
