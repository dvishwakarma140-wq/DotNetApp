using System.Security.Cryptography;
using System.Text;
using DotNetApp.Application.Abstractions;
using DotNetApp.Application.Configuration;
using DotNetApp.Application.Services;
using DotNetApp.Domain.Entities;
using Moq;
using Xunit;

namespace DotNetApp.Application.Tests;

public sealed class AuthServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 14, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task LoginIssuesAccessAndRefreshTokensForValidCredentials()
    {
        var user = NewUser();
        var (service, store, passwords, accessTokens) = CreateService(user, verifyPassword: true);

        var result = await service.LoginAsync(user.Email, "correct password", CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal("access-token", result.AccessToken);
        Assert.Equal(300, result.ExpiresIn);
        Assert.Equal("Bearer", result.TokenType);
        Assert.Equal(Now.AddMinutes(5), result.AccessTokenExpiresAtUtc);
        Assert.Equal(Now.AddDays(7), result.RefreshTokenExpiresAtUtc);
        Assert.Equal(88, result.RefreshToken.Length);
        Assert.Equal(0, user.FailedLoginAttempts);
        store.Verify(x => x.AddRefreshToken(It.Is<RefreshToken>(token =>
            token.UserId == user.Id &&
            token.TokenHash == Hash(result.RefreshToken) &&
            token.TokenHash != result.RefreshToken)), Times.Once);
        accessTokens.Verify(x => x.Issue(user), Times.Once);
        passwords.Verify(x => x.Verify(user, "correct password"), Times.Once);
    }

    [Fact]
    public async Task FiveFailedLoginsLockAccountForConfiguredDuration()
    {
        var user = NewUser();
        var (service, store, passwords, _) = CreateService(user, verifyPassword: false);

        for (var attempt = 0; attempt < 5; attempt++)
        {
            Assert.Null(await service.LoginAsync(user.Email, "wrong password", CancellationToken.None));
        }

        Assert.Equal(Now.AddMinutes(15), user.LockedUntilUtc);
        Assert.Equal(0, user.FailedLoginAttempts);
        Assert.Null(await service.LoginAsync(user.Email, "correct password", CancellationToken.None));
        passwords.Verify(x => x.Verify(user, "wrong password"), Times.Exactly(5));
        passwords.Verify(x => x.Verify(user, "correct password"), Times.Once);
        store.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Exactly(5));
    }

    [Fact]
    public async Task RefreshRotatesTokenAndRevokedTokenCannotBeUsedAgain()
    {
        const string rawRefreshToken = "initial opaque refresh token";
        var user = NewUser();
        var original = new RefreshToken(user.Id, Hash(rawRefreshToken), Now.AddDays(7), Now);
        var (service, store, _, accessTokens) = CreateService(user, verifyPassword: true);
        store.Setup(x => x.FindRefreshTokenAsync(Hash(rawRefreshToken), It.IsAny<CancellationToken>()))
            .ReturnsAsync(original);

        var rotated = await service.RefreshAsync(rawRefreshToken, CancellationToken.None);

        Assert.NotNull(rotated);
        Assert.NotEqual(rawRefreshToken, rotated.RefreshToken);
        Assert.Equal(Now, original.RevokedAtUtc);
        Assert.Equal(Hash(rotated.RefreshToken), original.ReplacedByTokenHash);
        store.Verify(x => x.AddRefreshToken(It.Is<RefreshToken>(token =>
            token.TokenHash == Hash(rotated.RefreshToken))), Times.Once);

        Assert.Null(await service.RefreshAsync(rawRefreshToken, CancellationToken.None));
        accessTokens.Verify(x => x.Issue(user), Times.Once);
    }

    [Fact]
    public async Task LogoutRevokesRefreshTokenAndIsIdempotent()
    {
        const string rawRefreshToken = "refresh token to revoke";
        var token = new RefreshToken(Guid.NewGuid(), Hash(rawRefreshToken), Now.AddDays(7), Now);
        var (service, store, _, _) = CreateService(NewUser(), verifyPassword: true);
        store.Setup(x => x.FindRefreshTokenAsync(Hash(rawRefreshToken), It.IsAny<CancellationToken>()))
            .ReturnsAsync(token);

        await service.LogoutAsync(rawRefreshToken, CancellationToken.None);
        await service.LogoutAsync(rawRefreshToken, CancellationToken.None);

        Assert.Equal(Now, token.RevokedAtUtc);
        store.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task PublicRegistrationCreatesNonAdminWithOnlyPasswordHashStored()
    {
        var (service, store, _, _) = CreateService(null, verifyPassword: true);
        store.Setup(x => x.FindUserByEmailAsync("NEW@EXAMPLE.COM", It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);
        User? createdUser = null;
        store.Setup(x => x.AddUser(It.IsAny<User>())).Callback<User>(user => createdUser = user);

        var result = await service.RegisterAsync(
            "new@example.com", "New User", "long-enough-password", CancellationToken.None);

        Assert.NotNull(result);
        Assert.False(result.IsAdmin);
        Assert.Equal("hashed-password", createdUser!.PasswordHash);
        Assert.NotEqual("long-enough-password", createdUser.PasswordHash);
        Assert.Equal("new@example.com", result.Email);
    }

    [Fact]
    public async Task RegistrationDoesNotRevealDuplicateEmail()
    {
        var existingUser = NewUser();
        var (service, store, _, _) = CreateService(existingUser, verifyPassword: true);

        var result = await service.RegisterAsync(
            existingUser.Email, "Someone", "long-enough-password", CancellationToken.None);

        Assert.Null(result);
    }

    [Fact]
    public async Task MissingAndInactiveAccountsFailWithoutRevealingTheirState()
    {
        var (missingAccountService, missingStore, missingPasswords, _) = CreateService(null, verifyPassword: false);
        Assert.Null(await missingAccountService.LoginAsync(
            "unknown@example.com", "some-password", CancellationToken.None));
        missingPasswords.Verify(x => x.VerifyUnknownUser("some-password"), Times.Once);
        missingStore.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);

        var inactiveUser = NewUser();
        inactiveUser.Deactivate(Now);
        var (inactiveService, _, inactivePasswords, _) = CreateService(inactiveUser, verifyPassword: true);
        Assert.Null(await inactiveService.LoginAsync(
            inactiveUser.Email, "some-password", CancellationToken.None));
        inactivePasswords.Verify(x => x.Verify(inactiveUser, "some-password"), Times.Once);
    }

    private static (AuthService Service, Mock<IAuthStore> Store, Mock<IPasswordCredentialService> Passwords, Mock<IAccessTokenIssuer> AccessTokens)
        CreateService(User? user, bool verifyPassword)
    {
        var store = new Mock<IAuthStore>();
        var transaction = new Mock<IApplicationTransaction>();
        transaction.Setup(x => x.CommitAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        store.Setup(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(transaction.Object);
        store.Setup(x => x.FindUserByEmailAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        store.Setup(x => x.FindUserByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        store.Setup(x => x.FindRefreshTokenAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((RefreshToken?)null);
        store.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        var passwords = new Mock<IPasswordCredentialService>();
        passwords.Setup(x => x.Verify(It.IsAny<User>(), It.IsAny<string>())).Returns(verifyPassword);
        passwords.Setup(x => x.VerifyUnknownUser(It.IsAny<string>())).Returns(false);
        passwords.Setup(x => x.Hash(It.IsAny<User>(), It.IsAny<string>())).Returns("hashed-password");
        var accessTokens = new Mock<IAccessTokenIssuer>();
        accessTokens.Setup(x => x.Issue(It.IsAny<User>()))
            .Returns(new IssuedAccessToken("access-token", Now.AddMinutes(5)));
        var clock = new Mock<ISystemClock>();
        clock.SetupGet(x => x.UtcNow).Returns(Now);

        var settings = new AuthSettings();
        return (new AuthService(store.Object, passwords.Object, accessTokens.Object, clock.Object, settings),
            store, passwords, accessTokens);
    }

    private static User NewUser() => new("person@example.com", "Person", "stored-password-hash");

    private static string Hash(string value) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
}
