namespace MyApp.Application.Auth;

public sealed record AuthenticatedUser(string Id, string Email);

public enum AuthenticationFailureReason
{
    InvalidCredentials,
    LockedOut,
    Inactive
}

public sealed record UserAuthenticationResult(
    AuthenticatedUser? User,
    AuthenticationFailureReason? FailureReason)
{
    public static UserAuthenticationResult Success(AuthenticatedUser user) => new(user, null);

    public static UserAuthenticationResult Failure(AuthenticationFailureReason reason) => new(null, reason);
}

public sealed record AccessToken(string Value, int ExpiresInSeconds);

public sealed record RefreshTokenCreated(string Value, DateTimeOffset ExpiresAtUtc);

public sealed record RefreshTokenRotation(
    string UserId,
    string Email,
    string ReplacementToken,
    DateTimeOffset ReplacementExpiresAtUtc);

public sealed record AuthTokenResult(
    string AccessToken,
    string RefreshToken,
    int ExpiresIn,
    string TokenType,
    DateTimeOffset RefreshTokenExpiresAtUtc);
