# EduNation local test data

This is an explicit, development-only seeder for the local SQL Server Express database. It is never called by API startup and does not apply EF Core migrations.

## Safety

- Requires `ASPNETCORE_ENVIRONMENT=Development`.
- Accepts only the `EduNation` database on a local SQL Server Express instance.
- Runs as a dry run unless `--apply` is supplied.
- Refuses to overwrite conflicting demo institutions or unconfirmed existing test accounts.
- Uses the API project's User Secrets for the restricted `edunation_app` connection.
- Uses Windows integrated authentication only for the global subject-catalog item and global `SuperAdmin` role, which the application principal is intentionally not allowed to create.
- All institution-scoped records are created through the restricted application principal with the tenant session context enabled.
- Does not send email or modify the existing `Default Institution`.

## Run

From the repository root in PowerShell:

```powershell
$env:ASPNETCORE_ENVIRONMENT = 'Development'
dotnet run --project tools\EduNation.TestDataSeeder\EduNation.TestDataSeeder.csproj
```

The command above is a dry run. To create the records, provide a temporary password in the current PowerShell session:

```powershell
$env:EDUNATION_TEST_PASSWORD = Read-Host 'Temporary test password'
dotnet run --project tools\EduNation.TestDataSeeder\EduNation.TestDataSeeder.csproj -- --apply
```

## Repeatable administrative MFA E2E tests

From `EduNation.Web`, run:

```powershell
npm run test:e2e:admin
```

This command resets MFA only for the three exact local demo accounts (`owner@edunation.test`, `coordinator@edunation.test`, and `superadmin@edunation.test`), runs their real Brave MFA onboarding/login flows, and resets those accounts again afterward. The reset operation is restricted to Development and this computer's local `EduNation` SQL Server Express database. It does not change memberships, roles, passwords, or other accounts. The API rate limiter remains enabled.

You can also invoke the guarded reset directly from the repository root:

```powershell
$env:ASPNETCORE_ENVIRONMENT = 'Development'
dotnet run --project tools\EduNation.TestDataSeeder\EduNation.TestDataSeeder.csproj -- --reset-demo-mfa
```

## Demo accounts

All accounts use the temporary password supplied through the `EDUNATION_TEST_PASSWORD` environment variable. The seeder never stores that password in the repository or API configuration.

| Email | Role | Institution access |
|---|---|---|
| `owner@edunation.test` | Owner | Demo Academy and Demo Institute B |
| `coordinator@edunation.test` | Coordinator | Demo Academy |
| `teacher@edunation.test` | Teacher | Demo Academy |
| `student@edunation.test` | Student | Demo Academy |
| `guardian@edunation.test` | Guardian | Demo Academy |
| `superadmin@edunation.test` | SuperAdmin | Global |

Owner, Coordinator and SuperAdmin are subject to the application's MFA setup requirement before receiving a session token.

## Demo institutions

- EduNation Demo Academy: `d1000000-0000-4000-8000-000000000001` (`TEST-EDU-A`)
- EduNation Demo Institute B: `d1000000-0000-4000-8000-000000000002` (`TEST-EDU-B`)

The demo academy includes one student, one teacher, one guardian relationship, one subject, one course, one academic period, one section, one enrollment, one attendance record, one evaluation and one grade.

Use only in the local development database. Do not reuse these credentials in production or commit real credentials.
