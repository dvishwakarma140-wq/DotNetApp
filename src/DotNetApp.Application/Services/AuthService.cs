using System.Security.Cryptography;
using System.Text;
using DotNetApp.Application.Abstractions;
using DotNetApp.Application.Configuration;
using DotNetApp.Application.Models;
using DotNetApp.Domain.Entities;

namespace DotNetApp.Application.Services;

public sealed class AuthService(
    IAuthStore store,
    IPasswordCredentialService passwords,
    IAccessTokenIssuer accessTokens,
    ISystemClock clock,
    AuthSettings settings)
{
    public async Task<AuthTokenResponse?> LoginAsync(string email, string password, CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;
        await using var transaction = await store.BeginTransactionAsync(cancellationToken);
        var user = await store.FindUserByEmailAsync(User.NormalizeEmail(email), cancellationToken);
        var passwordIsValid = user is null
            ? passwords.VerifyUnknownUser(password)
            : passwords.Verify(user, password);
        if (user is null || !user.IsActive || user.IsLocked(now) || !passwordIsValid)
        {
            if (user is { IsActive: true } && !user.IsLocked(now))
            {
                user.RecordFailedLogin(now, settings.MaximumFailedLogins, TimeSpan.FromMinutes(settings.LockoutMinutes));
                await store.SaveChangesAsync(cancellationToken);
            }
            await transaction.CommitAsync(cancellationToken);
            return null;
        }

        user.RecordSuccessfulLogin(now);
        var issued = IssueRefreshToken(user, now);
        store.AddRefreshToken(issued.Entity);
        await store.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        var access = accessTokens.Issue(user);
        return new AuthTokenResponse(
            access.Value,
            settings.AccessTokenLifetimeMinutes * 60,
            "Bearer",
            access.ExpiresAtUtc,
            issued.RawToken,
            issued.Entity.ExpiresAtUtc);
    }

    public async Task<AuthTokenResponse?> RefreshAsync(string refreshToken, CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;
        await using var transaction = await store.BeginTransactionAsync(cancellationToken);
        var existing = await store.FindRefreshTokenAsync(HashToken(refreshToken), cancellationToken);
        if (existing is null || !existing.IsUsable(now))
        {
            await transaction.CommitAsync(cancellationToken);
            return null;
        }

        var user = await store.FindUserByIdAsync(existing.UserId, cancellationToken);
        if (user is null || !user.IsActive)
        {
            await transaction.CommitAsync(cancellationToken);
            return null;
        }

        var replacement = IssueRefreshToken(user, now);
        existing.Revoke(now, replacement.Entity.TokenHash);
        store.AddRefreshToken(replacement.Entity);
        await store.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        var access = accessTokens.Issue(user);
        return new AuthTokenResponse(
            access.Value,
            settings.AccessTokenLifetimeMinutes * 60,
            "Bearer",
            access.ExpiresAtUtc,
            replacement.RawToken,
            replacement.Entity.ExpiresAtUtc);
    }

    public async Task LogoutAsync(string refreshToken, CancellationToken cancellationToken)
    {
        await using var transaction = await store.BeginTransactionAsync(cancellationToken);
        var storedToken = await store.FindRefreshTokenAsync(HashToken(refreshToken), cancellationToken);
        if (storedToken is null || storedToken.RevokedAtUtc is not null)
        {
            await transaction.CommitAsync(cancellationToken);
            return;
        }

        storedToken.Revoke(clock.UtcNow);
        await store.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task<UserResponse?> RegisterAsync(
        string email, string displayName, string password, CancellationToken cancellationToken)
    {
        var user = new User(email.Trim(), displayName.Trim(), string.Empty);
        user.ChangePasswordHash(passwords.Hash(user, password), clock.UtcNow);
        var normalizedEmail = User.NormalizeEmail(email);
        if (await store.FindUserByEmailAsync(normalizedEmail, cancellationToken) is not null)
        {
            return null;
        }

        try
        {
            await using var transaction = await store.BeginTransactionAsync(cancellationToken);
            store.AddUser(user);
            await store.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DuplicateEmailException)
        {
            return null;
        }

        return ToResponse(user);
    }

    public async Task EnsureBootstrapAdminAsync(string email, string displayName, string password, CancellationToken cancellationToken)
    {
        var normalizedEmail = User.NormalizeEmail(email);
        if (await store.FindUserByEmailAsync(normalizedEmail, cancellationToken) is not null)
        {
            return;
        }

        var user = new User(email.Trim(), displayName.Trim(), string.Empty, isAdmin: true);
        user.ChangePasswordHash(passwords.Hash(user, password), clock.UtcNow);
        try
        {
            await using var transaction = await store.BeginTransactionAsync(cancellationToken);
            store.AddUser(user);
            await store.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DuplicateEmailException)
        {
            // Another application instance created the configured bootstrap user.
        }
    }

    private (string RawToken, RefreshToken Entity) IssueRefreshToken(User user, DateTimeOffset now)
    {
        var rawToken = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
        var entity = new RefreshToken(
            user.Id,
            HashToken(rawToken),
            now.AddDays(settings.RefreshTokenLifetimeDays),
            now);
        return (rawToken, entity);
    }

    private static string HashToken(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    internal static UserResponse ToResponse(User user) =>
        new(user.Id, user.Email, user.DisplayName, user.IsAdmin, user.IsActive, user.CreatedAtUtc);
}
