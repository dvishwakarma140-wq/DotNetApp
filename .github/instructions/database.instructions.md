---
applyTo: "**/*Repository.cs,**/*DbContext.cs,**/Migrations/**/*.cs"
---

# Database Standards

- Use EF Core.
- Use AsNoTracking for read-only queries where appropriate.
- Avoid N+1 queries.
- Use asynchronous database operations.
- Pass CancellationToken.
- Use transactions where required.
- Avoid loading unnecessary columns and records.
- Review migrations before creating a PR.
- Never execute migrations against production.