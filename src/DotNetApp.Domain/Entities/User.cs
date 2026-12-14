namespace DotNetApp.Domain.Entities;

public sealed class User
{
    private User() { }

    public User(string email, string displayName, string passwordHash, bool isAdmin = false)
    {
        Id = Guid.NewGuid();
        Email = email;
        NormalizedEmail = NormalizeEmail(email);
        DisplayName = displayName;
        PasswordHash = passwordHash;
        IsAdmin = isAdmin;
        IsActive = true;
        CreatedAtUtc = DateTimeOffset.UtcNow;
        UpdatedAtUtc = CreatedAtUtc;
    }

    public Guid Id { get; private set; }
    public string Email { get; private set; } = string.Empty;
    public string NormalizedEmail { get; private set; } = string.Empty;
    public string DisplayName { get; private set; } = string.Empty;
    public string PasswordHash { get; private set; } = string.Empty;
    public bool IsAdmin { get; private set; }
    public bool IsActive { get; private set; }
    public int FailedLoginAttempts { get; private set; }
    public DateTimeOffset? LockedUntilUtc { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset UpdatedAtUtc { get; private set; }

    public bool IsLocked(DateTimeOffset now) => LockedUntilUtc is not null && LockedUntilUtc > now;

    public void RecordFailedLogin(DateTimeOffset now, int maximumAttempts, TimeSpan lockoutDuration)
    {
        if (IsLocked(now))
        {
            return;
        }

        FailedLoginAttempts++;
        if (FailedLoginAttempts >= maximumAttempts)
        {
            LockedUntilUtc = now.Add(lockoutDuration);
            FailedLoginAttempts = 0;
        }
        UpdatedAtUtc = now;
    }

    public void RecordSuccessfulLogin(DateTimeOffset now)
    {
        FailedLoginAttempts = 0;
        LockedUntilUtc = null;
        UpdatedAtUtc = now;
    }

    public void Update(string email, string displayName, bool isAdmin, DateTimeOffset now)
    {
        Email = email;
        NormalizedEmail = NormalizeEmail(email);
        DisplayName = displayName;
        IsAdmin = isAdmin;
        UpdatedAtUtc = now;
    }

    public void ChangePasswordHash(string passwordHash, DateTimeOffset now)
    {
        PasswordHash = passwordHash;
        UpdatedAtUtc = now;
    }

    public void Deactivate(DateTimeOffset now)
    {
        IsActive = false;
        UpdatedAtUtc = now;
    }

    public static string NormalizeEmail(string email) => email.Trim().ToUpperInvariant();
}
