
# Project Development Guidelines

## Architecture

The application follows Clean Architecture.

- API: HTTP endpoints and request handling.
- Application: Business logic and use cases.
- Domain: Entities and business rules.
- Infrastructure: Database, repositories and external services.

## Development Rules

1. Controllers must not contain business logic.
2. Business logic belongs in Application services.
3. Database access belongs in Infrastructure.
4. Use constructor dependency injection.
5. Use DTOs for API requests and responses.
6. Use Entity Framework Core asynchronously.
7. Use proper validation.
8. Use centralized exception handling.
9. Follow existing naming conventions.
10. Maintain backward compatibility.

## Database

- Use EF Core migrations.
- Avoid unnecessary database calls.
- Use transactions for operations requiring consistency.
- Never change production databases directly.

## API

- Follow REST conventions.
- Return appropriate HTTP status codes.
- Implement authorization where required.
- Validate all incoming requests.

## Quality

- Run dotnet build.
- Run dotnet test.
- Do not introduce compiler warnings unnecessarily.
- Maintain existing functionality.
