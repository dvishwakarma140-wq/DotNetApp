using System.ComponentModel.DataAnnotations;

namespace MyApp.Application.Auth;

public sealed class AuthService(
    IUserAuthenticator userAuthenticator,
    IAccessTokenGenerator accessTokenGenerator,
    IRefreshTokenStore refreshTokenStore) : IAuthService
{
    public async Task<AuthTokenResult> LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Validate(request);

        var authentication = await userAuthenticator.AuthenticateAsync(
            request.Email.Trim(),
            request.Password,
            cancellationToken);

        if (authentication.User is null)
        {
            throw new AuthenticationFailedException();
        }

        return await CreateTokensAsync(authentication.User, cancellationToken);
    }

    public async Task<AuthTokenResult> RefreshAsync(
        string? refreshToken,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            throw new AuthenticationFailedException();
        }

        var rotation = await refreshTokenStore.RotateAsync(refreshToken, cancellationToken);
        if (rotation is null)
        {
            throw new AuthenticationFailedException();
        }

        var accessToken = accessTokenGenerator.CreateAccessToken(
            new AuthenticatedUser(rotation.UserId, rotation.Email));

        return new AuthTokenResult(
            accessToken.Value,
            rotation.ReplacementToken,
            accessToken.ExpiresInSeconds,
            "Bearer",
            rotation.ReplacementExpiresAtUtc);
    }

    public Task LogoutAsync(string? refreshToken, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        return string.IsNullOrWhiteSpace(refreshToken)
            ? Task.CompletedTask
            : refreshTokenStore.RevokeAsync(refreshToken, cancellationToken);
    }

    private async Task<AuthTokenResult> CreateTokensAsync(
        AuthenticatedUser user,
        CancellationToken cancellationToken)
    {
        var accessToken = accessTokenGenerator.CreateAccessToken(user);
        var refreshToken = await refreshTokenStore.CreateAsync(user.Id, cancellationToken);

        return new AuthTokenResult(
            accessToken.Value,
            refreshToken.Value,
            accessToken.ExpiresInSeconds,
            "Bearer",
            refreshToken.ExpiresAtUtc);
    }

    private static void Validate(LoginRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var validationResults = new List<ValidationResult>();
        if (Validator.TryValidateObject(
                request,
                new ValidationContext(request),
                validationResults,
                validateAllProperties: true))
        {
            return;
        }

        var errors = validationResults
            .SelectMany(result =>
                (result.MemberNames.Any() ? result.MemberNames : ["request"])
                .Select(member => new { Member = member, Error = result.ErrorMessage ?? "Invalid value." }))
            .GroupBy(item => item.Member)
            .ToDictionary(
                group => group.Key,
                group => group.Select(item => item.Error).Distinct().ToArray());

        throw new RequestValidationException(errors);
    }
}
