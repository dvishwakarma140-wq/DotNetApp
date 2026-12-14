using DotNetApp.Application.Abstractions;
using DotNetApp.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using System.Security.Cryptography;

namespace DotNetApp.Infrastructure.Security;

public sealed class PasswordCredentialService : IPasswordCredentialService
{
    private readonly IPasswordHasher<User> passwordHasher;
    private readonly User dummyUser;

    public PasswordCredentialService(IPasswordHasher<User> passwordHasher)
    {
        this.passwordHasher = passwordHasher;
        dummyUser = new User("invalid@invalid.local", "Invalid", string.Empty);
        var dummyPassword = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
        dummyUser.ChangePasswordHash(passwordHasher.HashPassword(dummyUser, dummyPassword), DateTimeOffset.UtcNow);
    }

    public string Hash(User user, string password) => passwordHasher.HashPassword(user, password);

    public bool Verify(User user, string password)
    {
        var result = passwordHasher.VerifyHashedPassword(user, user.PasswordHash, password);
        return result is PasswordVerificationResult.Success or PasswordVerificationResult.SuccessRehashNeeded;
    }

    public bool VerifyUnknownUser(string password)
    {
        var result = passwordHasher.VerifyHashedPassword(dummyUser, dummyUser.PasswordHash, password);
        return result is PasswordVerificationResult.Success or PasswordVerificationResult.SuccessRehashNeeded;
    }
}
