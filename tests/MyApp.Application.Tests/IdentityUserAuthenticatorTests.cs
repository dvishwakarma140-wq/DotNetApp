using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using MyApp.Application.Auth;
using MyApp.Infrastructure.Identity;
using MyApp.Infrastructure.Persistence;

namespace MyApp.Application.Tests;

public sealed class IdentityUserAuthenticatorTests
{
    [Fact]
    public async Task AuthenticateAsync_FiveFailedPasswordsCauseFifteenMinuteLockout()
    {
        await using var provider = CreateIdentityProvider();
        await using var scope = provider.CreateAsyncScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var authenticator = scope.ServiceProvider.GetRequiredService<IUserAuthenticator>();
        var user = new ApplicationUser
        {
            UserName = "person@example.com",
            Email = "person@example.com"
        };
        var creation = await userManager.CreateAsync(user, "CorrectPassword@123");
        Assert.True(creation.Succeeded, string.Join("; ", creation.Errors.Select(error => error.Description)));

        for (var attempt = 0; attempt < 4; attempt++)
        {
            var result = await authenticator.AuthenticateAsync(
                user.Email,
                "IncorrectPassword@123",
                CancellationToken.None);
            Assert.Equal(AuthenticationFailureReason.InvalidCredentials, result.FailureReason);
        }

        var fifthFailedAttempt = await authenticator.AuthenticateAsync(
            user.Email,
            "IncorrectPassword@123",
            CancellationToken.None);
        Assert.Equal(AuthenticationFailureReason.LockedOut, fifthFailedAttempt.FailureReason);

        var lockedOut = await authenticator.AuthenticateAsync(
            user.Email,
            "CorrectPassword@123",
            CancellationToken.None);

        Assert.Equal(AuthenticationFailureReason.LockedOut, lockedOut.FailureReason);
        Assert.True(await userManager.IsLockedOutAsync(user));
        var lockoutDuration = user.LockoutEnd!.Value - DateTimeOffset.UtcNow;
        Assert.InRange(
            lockoutDuration,
            TimeSpan.FromMinutes(15) - TimeSpan.FromSeconds(5),
            TimeSpan.FromMinutes(15) + TimeSpan.FromSeconds(5));
    }

    [Fact]
    public async Task AuthenticateAsync_InactiveUserCannotAuthenticate()
    {
        await using var provider = CreateIdentityProvider();
        await using var scope = provider.CreateAsyncScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var authenticator = scope.ServiceProvider.GetRequiredService<IUserAuthenticator>();
        var user = new ApplicationUser
        {
            UserName = "inactive@example.com",
            Email = "inactive@example.com",
            IsActive = false
        };
        var creation = await userManager.CreateAsync(user, "CorrectPassword@123");
        Assert.True(creation.Succeeded, string.Join("; ", creation.Errors.Select(error => error.Description)));

        var result = await authenticator.AuthenticateAsync(
            user.Email,
            "CorrectPassword@123",
            CancellationToken.None);

        Assert.Equal(AuthenticationFailureReason.Inactive, result.FailureReason);
        Assert.Equal(0, user.AccessFailedCount);
    }

    private static ServiceProvider CreateIdentityProvider()
    {
        var services = new ServiceCollection();
        services.AddLogging(builder => builder.SetMinimumLevel(LogLevel.Warning));
        services.AddHttpContextAccessor();
        services.AddAuthentication();
        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseInMemoryDatabase(Guid.NewGuid().ToString()));
        services.AddIdentityCore<ApplicationUser>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.Password.RequiredLength = 12;
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireNonAlphanumeric = true;
                options.Lockout.AllowedForNewUsers = true;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
            })
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddSignInManager();
        services.AddScoped<IUserAuthenticator, IdentityUserAuthenticator>();

        return services.BuildServiceProvider(validateScopes: true);
    }
}
