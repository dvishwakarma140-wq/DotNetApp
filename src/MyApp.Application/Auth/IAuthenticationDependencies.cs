namespace MyApp.Application.Auth;

public interface IUserAuthenticator
{
    Task<UserAuthenticationResult> AuthenticateAsync(
        string email,
        string password,
        CancellationToken cancellationToken);
}

public interface IAccessTokenGenerator
{
    AccessToken CreateAccessToken(AuthenticatedUser user);
}

public interface IRefreshTokenStore
{
    Task<RefreshTokenCreated> CreateAsync(string userId, CancellationToken cancellationToken);

    Task<RefreshTokenRotation?> RotateAsync(string refreshToken, CancellationToken cancellationToken);

    Task RevokeAsync(string refreshToken, CancellationToken cancellationToken);
}
