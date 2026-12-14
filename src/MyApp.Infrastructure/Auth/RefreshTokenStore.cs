using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using MyApp.Application.Auth;
using MyApp.Domain.Entities;
using MyApp.Infrastructure.Identity;
using MyApp.Infrastructure.Persistence;
using Microsoft.Extensions.Options;

namespace MyApp.Infrastructure.Auth;

public sealed class RefreshTokenStore(
    ApplicationDbContext dbContext,
    IOptions<JwtSettings> jwtSettings,
    TimeProvider timeProvider) : IRefreshTokenStore
{
    public async Task<RefreshTokenCreated> CreateAsync(
        string userId,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var now = timeProvider.GetUtcNow();
        var token = GenerateToken();
        var expiresAt = now.AddDays(jwtSettings.Value.RefreshTokenDays);
        dbContext.RefreshTokens.Add(new RefreshToken(userId, HashToken(token), now, expiresAt));
        await dbContext.SaveChangesAsync(cancellationToken);

        return new RefreshTokenCreated(token, expiresAt);
    }

    public async Task<RefreshTokenRotation?> RotateAsync(
        string refreshToken,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            return null;
        }

        cancellationToken.ThrowIfCancellationRequested();
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var tokenHash = HashToken(refreshToken);
        var match = await (
            from token in dbContext.RefreshTokens
            join user in dbContext.Users on token.UserId equals user.Id
            where token.TokenHash == tokenHash
            select new { Token = token, UserId = user.Id, Email = user.Email, user.IsActive })
            .SingleOrDefaultAsync(cancellationToken);

        if (match is null || !match.Token.IsActive(timeProvider.GetUtcNow()))
        {
            return null;
        }

        var now = timeProvider.GetUtcNow();
        if (!match.IsActive)
        {
            match.Token.Revoke(now);
            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return null;
        }

        var replacement = GenerateToken();
        var replacementHash = HashToken(replacement);
        var replacementExpiresAt = now.AddDays(jwtSettings.Value.RefreshTokenDays);
        match.Token.Revoke(now, replacementHash);
        dbContext.RefreshTokens.Add(
            new RefreshToken(match.UserId, replacementHash, now, replacementExpiresAt));

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            await transaction.RollbackAsync(cancellationToken);
            return null;
        }

        return new RefreshTokenRotation(
            match.UserId,
            match.Email ?? string.Empty,
            replacement,
            replacementExpiresAt);
    }

    public async Task RevokeAsync(string refreshToken, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            return;
        }

        cancellationToken.ThrowIfCancellationRequested();
        var tokenHash = HashToken(refreshToken);
        var storedToken = await dbContext.RefreshTokens
            .SingleOrDefaultAsync(token => token.TokenHash == tokenHash, cancellationToken);

        if (storedToken is null || !storedToken.IsActive(timeProvider.GetUtcNow()))
        {
            return;
        }

        storedToken.Revoke(timeProvider.GetUtcNow());
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private static string GenerateToken()
    {
        var bytes = RandomNumberGenerator.GetBytes(64);
        return Convert.ToBase64String(bytes)
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
    }

    private static string HashToken(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
