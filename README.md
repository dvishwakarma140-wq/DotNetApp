# MyApp

ASP.NET Core 10 authentication API, organized using Clean Architecture:

- `src/MyApp.Api` — HTTP endpoints, JWT and refresh-cookie configuration, and exception handling.
- `src/MyApp.Application` — authentication use cases and ports.
- `src/MyApp.Domain` — refresh-token rules.
- `src/MyApp.Infrastructure` — ASP.NET Core Identity, EF Core, SQL Server, and token implementations.
- `tests/MyApp.Application.Tests` — use-case and Identity tests; no production database is used.

## Configuration and local setup

The committed `appsettings.json` contains only a placeholder JWT signing key and a local SQL Server connection-string example. The API intentionally refuses to start while the signing key remains a placeholder. Set real development values in user secrets or environment variables; never commit them.

```sh
dotnet user-secrets init --project src/MyApp.Api
dotnet user-secrets set "Jwt:SigningKey" "<random secret of at least 32 bytes>" --project src/MyApp.Api
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "<local SQL Server connection string>" --project src/MyApp.Api
```

Identity users must be provisioned through a trusted application/administrative process that uses `UserManager<ApplicationUser>`; this API does not include public registration or insecure test-user seeding.

## Authentication endpoints

- `POST /api/auth/login` — JSON `{ "email": "...", "password": "..." }`; returns `{ "accessToken": "...", "expiresIn": 300, "tokenType": "Bearer" }`. A refresh token is only sent in the `refreshToken` HttpOnly, Secure, SameSite=Strict cookie.
- `POST /api/auth/refresh` — no request body; reads and rotates the refresh-token cookie.
- `POST /api/auth/logout` — revokes only the refresh-token session in the cookie and clears it.

Access tokens default to 5 minutes, refresh tokens to 14 days. Identity locks accounts after 5 failed password attempts for 15 minutes. Keep these settings and the cookie security attributes enabled when deploying.

## Database migrations

The initial EF Core migration creates the ASP.NET Core Identity tables and the refresh-token table. Review the migration and apply it only to an explicitly selected non-production database:

```sh
dotnet ef database update --project src/MyApp.Infrastructure --startup-project src/MyApp.Api
```

No migration is applied automatically at API startup.

## Validation

```sh
dotnet restore MyApp.slnx
dotnet build MyApp.slnx
dotnet test MyApp.slnx
```