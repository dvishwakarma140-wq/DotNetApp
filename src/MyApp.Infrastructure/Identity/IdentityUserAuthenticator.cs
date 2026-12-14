using Microsoft.AspNetCore.Identity;
using MyApp.Application.Auth;
using MyApp.Infrastructure.Persistence;

namespace MyApp.Infrastructure.Identity;

public sealed class IdentityUserAuthenticator(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager) : IUserAuthenticator
{
    public async Task<UserAuthenticationResult> AuthenticateAsync(
        string email,
        string password,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            return UserAuthenticationResult.Failure(AuthenticationFailureReason.InvalidCredentials);
        }

        if (!user.IsActive)
        {
            return UserAuthenticationResult.Failure(AuthenticationFailureReason.Inactive);
        }

        cancellationToken.ThrowIfCancellationRequested();
        var signInResult = await signInManager.CheckPasswordSignInAsync(
            user,
            password,
            lockoutOnFailure: true);

        if (signInResult.IsLockedOut)
        {
            return UserAuthenticationResult.Failure(AuthenticationFailureReason.LockedOut);
        }

        if (!signInResult.Succeeded)
        {
            return UserAuthenticationResult.Failure(AuthenticationFailureReason.InvalidCredentials);
        }

        if (!user.IsActive)
        {
            return UserAuthenticationResult.Failure(AuthenticationFailureReason.Inactive);
        }

        return UserAuthenticationResult.Success(
            new AuthenticatedUser(user.Id, user.Email ?? email));
    }
}
