using System.ComponentModel.DataAnnotations;

namespace MyApp.Application.Auth;

public sealed class LoginRequest
{
    [Required]
    [EmailAddress]
    [StringLength(256)]
    public required string Email { get; init; }

    [Required]
    [StringLength(1024, MinimumLength = 1)]
    public required string Password { get; init; }
}
