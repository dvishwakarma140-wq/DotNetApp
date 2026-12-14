namespace DotNetApp.Application.Models;

public sealed record AuthTokenResponse(
    string AccessToken,
    int ExpiresIn,
    string TokenType,
    DateTimeOffset AccessTokenExpiresAtUtc,
    string RefreshToken,
    DateTimeOffset RefreshTokenExpiresAtUtc);

public sealed record UserResponse(
    Guid Id,
    string Email,
    string DisplayName,
    bool IsAdmin,
    bool IsActive,
    DateTimeOffset CreatedAtUtc);

public sealed record CreateUserCommand(string Email, string DisplayName, string Password, bool IsAdmin = false);
public sealed record UpdateUserCommand(string Email, string DisplayName, bool IsAdmin);
public enum UserUpdateFailure { None, NotFound, EmailUnavailable }
public sealed record UserUpdateResult(UserResponse? User, UserUpdateFailure Failure);
