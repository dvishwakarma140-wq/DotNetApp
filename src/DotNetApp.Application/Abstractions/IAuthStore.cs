using DotNetApp.Domain.Entities;

namespace DotNetApp.Application.Abstractions;

public interface IAuthStore
{
    Task<IApplicationTransaction> BeginTransactionAsync(CancellationToken cancellationToken);
    Task<User?> FindUserByEmailAsync(string normalizedEmail, CancellationToken cancellationToken);
    Task<User?> FindUserByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<IReadOnlyList<User>> GetUsersAsync(CancellationToken cancellationToken);
    Task<RefreshToken?> FindRefreshTokenAsync(string tokenHash, CancellationToken cancellationToken);
    void AddUser(User user);
    void AddRefreshToken(RefreshToken refreshToken);
    Task SaveChangesAsync(CancellationToken cancellationToken);
}

public interface IApplicationTransaction : IAsyncDisposable
{
    Task CommitAsync(CancellationToken cancellationToken);
}

public sealed class DuplicateEmailException : Exception { }
