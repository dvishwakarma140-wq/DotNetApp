using Moq;
using MyApp.Application.Auth;

namespace MyApp.Application.Tests;

public sealed class AuthServiceTests
{
    private static readonly DateTimeOffset RefreshExpiry = new(2030, 1, 15, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task LoginAsync_WithValidCredentials_ReturnsAccessAndRefreshTokens()
    {
        var (service, userAuthenticator, accessTokenGenerator, refreshTokenStore) = CreateService();
        var user = new AuthenticatedUser("user-123", "person@example.com");
        userAuthenticator
            .Setup(authenticator => authenticator.AuthenticateAsync(
                user.Email, "CorrectPassword!", It.IsAny<CancellationToken>()))
            .ReturnsAsync(UserAuthenticationResult.Success(user));
        accessTokenGenerator
            .Setup(generator => generator.CreateAccessToken(user))
            .Returns(new AccessToken("access-token", 300));
        refreshTokenStore
            .Setup(store => store.CreateAsync(user.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RefreshTokenCreated("refresh-token", RefreshExpiry));

        var result = await service.LoginAsync(
            new LoginRequest { Email = user.Email, Password = "CorrectPassword!" },
            CancellationToken.None);

        Assert.Equal("access-token", result.AccessToken);
        Assert.Equal("refresh-token", result.RefreshToken);
        Assert.Equal(300, result.ExpiresIn);
        Assert.Equal("Bearer", result.TokenType);
        Assert.Equal(RefreshExpiry, result.RefreshTokenExpiresAtUtc);
        refreshTokenStore.Verify(
            store => store.CreateAsync(user.Id, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Theory]
    [InlineData(AuthenticationFailureReason.InvalidCredentials)]
    [InlineData(AuthenticationFailureReason.LockedOut)]
    [InlineData(AuthenticationFailureReason.Inactive)]
    public async Task LoginAsync_WhenAuthenticationFails_ReturnsGenericUnauthorized(
        AuthenticationFailureReason reason)
    {
        var (service, userAuthenticator, accessTokenGenerator, refreshTokenStore) = CreateService();
        userAuthenticator
            .Setup(authenticator => authenticator.AuthenticateAsync(
                It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(UserAuthenticationResult.Failure(reason));

        var exception = await Assert.ThrowsAsync<AuthenticationFailedException>(() =>
            service.LoginAsync(
                new LoginRequest { Email = "person@example.com", Password = "wrong" },
                CancellationToken.None));

        Assert.Equal("Authentication failed.", exception.Message);
        accessTokenGenerator.VerifyNoOtherCalls();
        refreshTokenStore.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task RefreshAsync_RotatesRefreshTokenAndReturnsNewAccessToken()
    {
        const string currentRefreshToken = "current-refresh-token";
        const string replacementRefreshToken = "replacement-refresh-token";
        var user = new AuthenticatedUser("user-123", "person@example.com");
        var (service, _, accessTokenGenerator, refreshTokenStore) = CreateService();
        refreshTokenStore
            .Setup(store => store.RotateAsync(currentRefreshToken, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RefreshTokenRotation(
                user.Id,
                user.Email,
                replacementRefreshToken,
                RefreshExpiry));
        accessTokenGenerator
            .Setup(generator => generator.CreateAccessToken(user))
            .Returns(new AccessToken("new-access-token", 300));

        var result = await service.RefreshAsync(currentRefreshToken, CancellationToken.None);

        Assert.Equal("new-access-token", result.AccessToken);
        Assert.Equal(replacementRefreshToken, result.RefreshToken);
        Assert.Equal(300, result.ExpiresIn);
        refreshTokenStore.Verify(
            store => store.RotateAsync(currentRefreshToken, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task RefreshAsync_WhenTokenWasAlreadyRotated_RejectsReplay()
    {
        const string replayedRefreshToken = "replayed-refresh-token";
        var (service, _, accessTokenGenerator, refreshTokenStore) = CreateService();
        refreshTokenStore
            .Setup(store => store.RotateAsync(replayedRefreshToken, It.IsAny<CancellationToken>()))
            .ReturnsAsync((RefreshTokenRotation?)null);

        await Assert.ThrowsAsync<AuthenticationFailedException>(() =>
            service.RefreshAsync(replayedRefreshToken, CancellationToken.None));

        accessTokenGenerator.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task LogoutAsync_RevokesOnlyTheSuppliedRefreshToken()
    {
        const string currentRefreshToken = "this-session-refresh-token";
        var (service, _, _, refreshTokenStore) = CreateService();
        refreshTokenStore
            .Setup(store => store.RevokeAsync(currentRefreshToken, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        await service.LogoutAsync(currentRefreshToken, CancellationToken.None);

        refreshTokenStore.Verify(
            store => store.RevokeAsync(currentRefreshToken, It.IsAny<CancellationToken>()),
            Times.Once);
        refreshTokenStore.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task LogoutAsync_WithoutRefreshToken_DoesNotRevokeAnySession()
    {
        var (service, _, _, refreshTokenStore) = CreateService();

        await service.LogoutAsync(null, CancellationToken.None);

        refreshTokenStore.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task LoginAsync_WithInvalidRequest_ReturnsValidationErrorsBeforeAuthentication()
    {
        var (service, userAuthenticator, _, _) = CreateService();

        var exception = await Assert.ThrowsAsync<RequestValidationException>(() =>
            service.LoginAsync(
                new LoginRequest { Email = "not-an-email", Password = string.Empty },
                CancellationToken.None));

        Assert.Contains("Email", exception.Errors.Keys);
        Assert.Contains("Password", exception.Errors.Keys);
        userAuthenticator.VerifyNoOtherCalls();
    }

    private static (
        AuthService Service,
        Mock<IUserAuthenticator> UserAuthenticator,
        Mock<IAccessTokenGenerator> AccessTokenGenerator,
        Mock<IRefreshTokenStore> RefreshTokenStore) CreateService()
    {
        var userAuthenticator = new Mock<IUserAuthenticator>(MockBehavior.Strict);
        var accessTokenGenerator = new Mock<IAccessTokenGenerator>(MockBehavior.Strict);
        var refreshTokenStore = new Mock<IRefreshTokenStore>(MockBehavior.Strict);

        return (
            new AuthService(
                userAuthenticator.Object,
                accessTokenGenerator.Object,
                refreshTokenStore.Object),
            userAuthenticator,
            accessTokenGenerator,
            refreshTokenStore);
    }
}
