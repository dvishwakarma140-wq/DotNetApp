---
applyTo: "**/*Controller.cs"
---

# ASP.NET Core API Standards

- Controllers must remain thin.
- Business logic belongs in application services.
- Use request and response DTOs.
- Use proper HTTP status codes.
- Validate incoming requests.
- Apply authentication and authorization.
- Use asynchronous endpoints.
- Pass CancellationToken to services.
- Do not expose internal exceptions.