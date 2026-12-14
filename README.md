# DotNetApp

Initial .NET 10 Clean Architecture implementation for KAN-2 authentication.

## Features

- `POST /api/auth/register` creates a standard (non-admin) account.
- `POST /api/auth/login` authenticates by email/password and returns a JWT access token plus an opaque refresh token.
- `POST /api/auth/refresh` rotates a valid refresh token.
- `POST /api/auth/logout` revokes the supplied refresh token and is safe to repeat.
- `/api/users` supports admin-only create, list, get, update, and soft-deactivation operations.
- Login responses do not disclose whether an account is missing, inactive, locked, or has a wrong password. Registration uses the same generic response for duplicate addresses.
- The deployment ingress/gateway must limit `/api/auth/login` to five requests per minute per verified client IP across all API replicas. Five failed password checks also lock an active account for 15 minutes; the counter and lock timestamp are stored in SQL Server.

Passwords are stored as ASP.NET Core Identity password hashes. Refresh tokens are generated from cryptographically secure random bytes, returned as Base64, and stored only as SHA-256 hashes. Access tokens default to five minutes; refresh tokens default to seven days.

## Configuration and database

Configure these values through deployment environment variables or another secret provider; no signing key or bootstrap credentials are supplied in the repository:

- `ConnectionStrings__DefaultConnection`: SQL Server connection string.
- `Jwt__SigningKey`: random secret of at least 32 UTF-8 bytes.
- `Jwt__Issuer` and `Jwt__Audience`: expected JWT issuer and audience.
- Optional `Auth__BootstrapAdmin__Email`, `Auth__BootstrapAdmin__DisplayName`, and `Auth__BootstrapAdmin__Password`: provide both email and password to create the first administrator. The configured user is only created when that email is absent; credentials are not reset on later startups.
- Optional `Auth__AccessTokenLifetimeMinutes` (1–60) and `Auth__RefreshTokenLifetimeDays` (1–90). Lockout settings are also configurable through `Auth__MaximumFailedLogins` and `Auth__LockoutMinutes`.

Apply the checked-in EF Core migration to the intended development/deployment database before starting an instance with bootstrap credentials:

```sh
dotnet ef database update \
  --project src/DotNetApp.Infrastructure \
  --startup-project src/DotNetApp.Api
```

The application does not migrate databases automatically. The API does not enforce per-IP throttling itself. Configure the trusted ingress/gateway to apply the login limit across all replicas, and have it discard client-supplied forwarding headers before setting its own verified client IP.

## Validation

Run `dotnet restore`, `dotnet build`, and `dotnet test`. The projects target .NET 10.