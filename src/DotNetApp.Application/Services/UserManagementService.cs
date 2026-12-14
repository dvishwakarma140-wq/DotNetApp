using DotNetApp.Application.Abstractions;
using DotNetApp.Application.Models;
using DotNetApp.Domain.Entities;

namespace DotNetApp.Application.Services;

public sealed class UserManagementService(
    IAuthStore store,
    IPasswordCredentialService passwords,
    ISystemClock clock)
{
    public async Task<IReadOnlyList<UserResponse>> ListAsync(CancellationToken cancellationToken)
    {
        var users = await store.GetUsersAsync(cancellationToken);
        return users.Select(AuthService.ToResponse).ToArray();
    }

    public async Task<UserResponse?> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        var user = await store.FindUserByIdAsync(id, cancellationToken);
        return user is null ? null : AuthService.ToResponse(user);
    }

    public async Task<UserResponse?> CreateAsync(CreateUserCommand command, CancellationToken cancellationToken)
    {
        var normalizedEmail = User.NormalizeEmail(command.Email);
        if (await store.FindUserByEmailAsync(normalizedEmail, cancellationToken) is not null)
        {
            return null;
        }

        var user = new User(command.Email.Trim(), command.DisplayName.Trim(), string.Empty, command.IsAdmin);
        user.ChangePasswordHash(passwords.Hash(user, command.Password), clock.UtcNow);
        try
        {
            await using var transaction = await store.BeginTransactionAsync(cancellationToken);
            store.AddUser(user);
            await store.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return AuthService.ToResponse(user);
        }
        catch (DuplicateEmailException)
        {
            return null;
        }
    }

    public async Task<UserUpdateResult> UpdateAsync(
        Guid id, UpdateUserCommand command, string? password, CancellationToken cancellationToken)
    {
        var user = await store.FindUserByIdAsync(id, cancellationToken);
        if (user is null)
        {
            return new UserUpdateResult(null, UserUpdateFailure.NotFound);
        }

        var normalizedEmail = User.NormalizeEmail(command.Email);
        var emailOwner = await store.FindUserByEmailAsync(normalizedEmail, cancellationToken);
        if (emailOwner is not null && emailOwner.Id != id)
        {
            return new UserUpdateResult(null, UserUpdateFailure.EmailUnavailable);
        }

        await using var transaction = await store.BeginTransactionAsync(cancellationToken);
        var now = clock.UtcNow;
        user.Update(command.Email.Trim(), command.DisplayName.Trim(), command.IsAdmin, now);
        if (!string.IsNullOrWhiteSpace(password))
        {
            user.ChangePasswordHash(passwords.Hash(user, password), now);
        }

        try
        {
            await store.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return new UserUpdateResult(AuthService.ToResponse(user), UserUpdateFailure.None);
        }
        catch (DuplicateEmailException)
        {
            return new UserUpdateResult(null, UserUpdateFailure.EmailUnavailable);
        }
    }

    public async Task<bool> DeactivateAsync(Guid id, CancellationToken cancellationToken)
    {
        var user = await store.FindUserByIdAsync(id, cancellationToken);
        if (user is null)
        {
            return false;
        }

        await using var transaction = await store.BeginTransactionAsync(cancellationToken);
        user.Deactivate(clock.UtcNow);
        await store.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }
}
