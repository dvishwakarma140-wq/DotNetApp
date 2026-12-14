using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Options;
using MyApp.Application.Auth;
using MyApp.Infrastructure.Auth;
using MyApp.Infrastructure.Identity;
using MyApp.Infrastructure.Persistence;

namespace MyApp.Application.Tests;

public sealed class RefreshTokenStoreTests
{
    [Fact]
    public async Task RotateAsync_StoresOnlyHashesAndRejectsReplayedTokens()
    {
        await using var dbContext = CreateDbContext();
        await AddUserAsync(dbContext);
        var store = CreateStore(dbContext);

        var original = await store.CreateAsync("user-id", CancellationToken.None);
        var originalRow = await dbContext.RefreshTokens.SingleAsync();
        Assert.NotEqual(original.Value, originalRow.TokenHash);
        Assert.Equal(64, originalRow.TokenHash.Length);

        var rotation = await store.RotateAsync(original.Value, CancellationToken.None);

        Assert.NotNull(rotation);
        Assert.NotEqual(original.Value, rotation.ReplacementToken);
        Assert.Equal(
            Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(
                System.Text.Encoding.UTF8.GetBytes(rotation.ReplacementToken))),
            (await dbContext.RefreshTokens.SingleAsync(token => token.Id != originalRow.Id)).TokenHash);
        Assert.NotNull(originalRow.RevokedAtUtc);

        var replay = await store.RotateAsync(original.Value, CancellationToken.None);

        Assert.Null(replay);
    }

    [Fact]
    public async Task RevokeAsync_RevokesOnlyTheSpecifiedSession()
    {
        await using var dbContext = CreateDbContext();
        await AddUserAsync(dbContext);
        var store = CreateStore(dbContext);
        var firstSession = await store.CreateAsync("user-id", CancellationToken.None);
        var secondSession = await store.CreateAsync("user-id", CancellationToken.None);

        await store.RevokeAsync(firstSession.Value, CancellationToken.None);

        var records = await dbContext.RefreshTokens.ToListAsync();
        Assert.True(records.Single(token => token.TokenHash == Hash(secondSession.Value)).IsActive(DateTimeOffset.UtcNow));
        Assert.False(records.Single(token => token.TokenHash == Hash(firstSession.Value)).IsActive(DateTimeOffset.UtcNow));
    }

    private static ApplicationDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(warnings =>
                warnings.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;
        return new ApplicationDbContext(options);
    }

    private static async Task AddUserAsync(ApplicationDbContext dbContext)
    {
        dbContext.Users.Add(new ApplicationUser
        {
            Id = "user-id",
            UserName = "person@example.com",
            Email = "person@example.com"
        });
        await dbContext.SaveChangesAsync();
    }

    private static RefreshTokenStore CreateStore(ApplicationDbContext dbContext) =>
        new(
            dbContext,
            Options.Create(new JwtSettings { RefreshTokenDays = 14 }),
            TimeProvider.System);

    private static string Hash(string token) =>
        Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(
            System.Text.Encoding.UTF8.GetBytes(token)));
}
