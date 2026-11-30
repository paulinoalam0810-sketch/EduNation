# EduNation agent instructions

## Project and product scope

EduNation is a multi-tenant education-management platform for schools and other education institutions. It is not limited to a student-management REST API. Treat only behavior present in the repository as implemented; keep planned modules clearly distinguished from working features.

The repository currently includes:
- Multi-institution identity, memberships, active-institution roles, permissions, invitations and tenant isolation.
- Student, teacher, guardian and institution administration.
- Academic periods, courses, campuses, education levels, subjects, course sections, weekly class schedules and enrollments.
- Attendance sessions and records, evaluations, grades, publication and academic reports.
- Student, teacher and guardian portals, including approved guardian-student relationships and role-scoped weekly schedules.
- Audit history, email outbox, institution-scoped financial settings, fee concepts, charges, adjustments, payments, receipts and statements, plus anonymous liveness and database-readiness health checks.

Do not describe future HR/payroll, library, transport, inventory, subscriptions, custom domains or production hosting as implemented until their code, tests and operational setup exist.

## Solution structure and technologies

- `EduNation.slnx`: solution entry point.
- `EduNation.Domain`: domain entities, invariants and enums; no framework dependencies.
- `EduNation.Application`: use cases, services, contracts and persistence abstractions.
- `EduNation.Infrastructure`: EF Core `ApplicationDbContext`, SQL Server mappings, migrations, repositories and persistence services.
- `EduNation.API`: ASP.NET Core controllers, authentication/authorization, tenant middleware, exception handling, background services and dependency-injection composition.
- `EduNation.Application.Tests`: xUnit unit/integration tests, Moq, SQLite in-memory tests and opt-in SQL Server integration tests.
- `EduNation.Web`: React, TypeScript, Vite, TanStack Query, Vitest and Playwright.

Production persistence uses SQL Server. SQLite is used for portable integration tests. SQL Server-specific row-level-security, session-context and least-privilege tests run against a disposable SQL Server instance in CI.

## Code conventions

- Preserve existing project, namespace, folder and endpoint names.
- Follow the existing nullable-reference-type, implicit-using and formatting conventions.
- Name asynchronous methods with the `Async` suffix and pass `CancellationToken` through asynchronous boundaries.
- Keep HTTP binding and HTTP-specific concerns in API. Keep business invariants and orchestration in Domain/Application. Keep EF Core and provider-specific behavior in Infrastructure.
- Do not expose `IQueryable`, `DbContext`, EF Core types or persistence implementation details outside Infrastructure.
- Avoid new dependencies and unrelated refactors unless they are needed for the approved scope.
- Prefer Postman-compatible HTTP contracts and clear ProblemDetails responses.

## Multi-tenancy and security

- Institution-scoped records must be filtered and written under the active institution context.
- Authorization must respect the active institution membership role; never infer access from a role held only in another institution.
- Preserve both application-level tenant filters and SQL Server row-level security. Test cross-institution reads and writes.
- Keep composite foreign keys and unique indexes institution-scoped where the domain requires them.
- Never expose SQL exceptions, provider details, connection strings, secrets, tokens, certificates or sensitive student data in responses, logs or commits.
- Payments, allocations, approved adjustments and audit history are append-only where the domain rules require immutability.
- Completed payments must not be annulled or refunded. Do not introduce cheque or online-payment processing without an explicit product decision.
- Do not apply migrations to the user's shared/local EduNation database as part of routine validation. Use SQLite tests or a disposable SQL Server database/CI environment.

## Implementation and review flow

1. Inspect the solution, relevant files, current Git status, tracked diff and untracked files. Preserve all existing user work.
2. For cross-layer or contract changes, assess dependency impact, security, compatibility and test requirements before implementation. Resolve material product ambiguity; do not pause for routine design choices.
3. Implement the smallest approved scope in the correct Clean Architecture layers and add tests for normal, invalid, unauthorized and cross-tenant behavior.
4. Run the applicable tests and build. For full validation use the sequential commands below; parallel project-reference builds have been unreliable in this repository.
5. Review the complete diff, including new files, migrations, SQL scripts and frontend behavior. Fix confirmed defects and material risks.
6. Run whitespace checks, inspect final Git status and report changed behavior, test results and remaining risks. Do not claim completion while required validation fails.

Do not run concurrent edits against shared files. A single implementation owner should make changes; test execution and independent read-only review should follow a stable diff.

## Build and test commands

Run from the repository root:

```powershell
dotnet build EduNation.slnx -m:1 /p:BuildInParallel=false
dotnet test EduNation.slnx -m:1 /p:BuildInParallel=false
git diff --check
git diff --cached --check
```

Frontend validation from `EduNation.Web`:

```powershell
npm test -- --run
npm run lint
npm run build
```

The EF migration command is:

```powershell
dotnet ef database update --project EduNation.Infrastructure/EduNation.Infrastructure.csproj --startup-project EduNation.API/EduNation.API.csproj
```

Use a dedicated migration connection for schema changes. Never use the runtime application SQL principal to apply migrations.

## Git restrictions

- Read-only Git inspection is allowed.
- Never stage, commit, push, pull, merge, rebase, reset, clean, restore or discard changes unless the user has explicitly authorized that specific operation.
- Never force-push or overwrite remote work. Do not stage unrelated files, screenshots, generated output, local settings or secrets.
- Verify the exact files to be staged and synchronized before any Git write operation.
