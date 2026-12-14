# Public demo deployment — MonsterASP.NET

EduNation can be hosted as one ASP.NET Core website: the API serves the built React application and forwards same-origin `/api` calls to its own controllers. The hosted SQL Server database is the only external application dependency.

## Important boundary

The MonsterASP.NET Free plan is for development, testing, learning and evaluation. It is not permitted for production workloads or production processing of personal data. The public EduNation site on this plan must remain a demonstration: use synthetic data only, do not upload real student documents, and do not use it for a school's day-to-day operations.

The Free plan currently lists 5 GB website storage, 256 MB RAM, one database up to 1 GB, limited traffic, no automatic daily backups, no AlwaysRunning, and HTTPS activation by support after the first upload. Inactive services may be archived after six months. Treat the service as disposable and keep independent backups.

## 1. Create the hosting resources

1. Create a free account at https://www.monsterasp.net/.
2. Verify the account and enable two-factor authentication in the hosting control panel.
3. Create one ASP.NET Core website and choose a free `runasp.net` subdomain.
4. Select .NET 10 / ASP.NET Core 10 for the website.
5. Create one MSSQL database in the same Free subscription.
6. Keep the database's main user for one-time schema imports and demo seeding only. Do not use it in the running website.
7. After migrations, create a separate application user with **Read+Write** permission and copy its **Local access** connection string. The provider recommends this for a website running inside its own hosting network; it normally uses `Encrypt=False`. Do not use the remote connection string for the deployed app.
8. Upload the first deployment package, then request HTTPS activation if it is not already active.

Provider guides:
- https://help.monsterasp.net/getting-started/first-steps/free-vs-premium
- https://help.monsterasp.net/websites/frameworks/react-aspnet-core
- https://help.monsterasp.net/websites/frameworks/aspnet-core-with-mssql
- https://help.monsterasp.net/websites/configuration/data-protection-keys
- https://help.monsterasp.net/databases/mssql/secure-connection

## 2. Configure website environment variables

Set these in the website's control panel (not in source files):

| Name | Value |
|---|---|
| `ASPNETCORE_ENVIRONMENT` | `Demo` |
| `AllowedHosts` | Exact website hostname, e.g. `your-site.runasp.net` |
| `App__PublicBaseUrl` | `https://your-site.runasp.net` |
| `ConnectionStrings__DefaultConnection` | The database's **Local access** connection string |
| `Jwt__Key` | A newly generated random secret of at least 32 UTF-8 bytes |
| `Jwt__Issuer` | `EduNation` |
| `Jwt__Audience` | `EduNation` |

The connection string must use SQL authentication (not Windows Integrated Security) and must include the database username and password supplied by the host. Do not commit it or paste it into GitHub.

The `Demo` environment is intentionally separate from `Development` and `Production`. It requires a persistent private Data Protection key folder, uses the host's private folder for encrypted demo documents, keeps email disabled, and disables document uploads because the Free plan does not provide malware scanning. Production's stricter S3, ClamAV and certificate requirements remain unchanged.

The application expects these private paths relative to the website content root:
- `../private/keys`
- `../private/documents`

MonsterASP documents that its private folder is outside `wwwroot`, writable by the application, and preserved across deployments. Do not move either path under the public web root.

## 3. Build the combined website

From the repository root in PowerShell:

```powershell
.\scripts\Publish-MonsterAsp.ps1
```

The script builds React into `EduNation.API/wwwroot`, publishes the .NET 10 API into `artifacts/monsterasp-publish`, creates `artifacts/EduNation-MonsterAsp.zip`, and generates an idempotent EF Core migration script at `artifacts/monsterasp-database.sql`. It does not include secrets or the local database.

Upload `artifacts/EduNation-MonsterAsp.zip` in the website's File manager, then use **Unzip** and choose `/wwwroot` as the target. For updates, select both **Overwrite existing files** and **Restart application pool before extracting**. The archive already contains the published files at its root (not inside an extra folder). Keep the provider's `/private` folder separate. See https://help.monsterasp.net/websites/deploy/zip-file.

## 4. Database initialization

Do not copy the local EduNation database or any local user records into the public demo. Create a fresh, empty hosted database. In the database's **Import** page, upload `artifacts/monsterasp-database.sql` and start the import. This is an idempotent script generated from the current EF Core migrations; inspect the import log and confirm there are no errors. The provider runs imports with database-owner privileges. Do not run schema migrations automatically at application startup. See https://help.monsterasp.net/databases/mssql/import-sql-file.

After migrations, create an additional database user in the hosting control panel with **Read+Write** permission (do not use the main database user in the running API). Copy that user's **Local access** connection string into `ConnectionStrings__DefaultConnection`. Before relying on the runtime login, run `scripts/Configure-MonsterAsp-ApplicationUser.sql` as the main database user: replace `REPLACE_WITH_ADDITIONAL_DATABASE_USERNAME` with the exact additional login name, then import the script. It removes broad built-in reader/writer role membership and grants the same least-privilege table permissions used by the local deployment. See https://help.monsterasp.net/databases/mssql/users.

Provision only the seven owner-controlled role accounts. The existing EduNation.TestDataSeeder is deliberately restricted to local SQL Server Express and must not be pointed at the hosted database. Use the EduNation.PublicDemoSeeder, which now creates one Demo Academy institution, exactly one account for each agreed role, and only the minimal Student, Teacher and Guardian profile records. It does not create visitor accounts or fictional courses, enrollments, attendance, evaluations or grades:

1. In the database's Users page, enable remote access for the **main database user**. Use its remote connection string (the server name contains `public.databaseasp.net`). For the seeder, keep `Encrypt=True` and change `TrustServerCertificate=True` to `TrustServerCertificate=False`; the provider's certificate chain is trusted by Microsoft.Data.SqlClient. The provider only permits the main database user to connect through SSMS/remote access; additional users are for application connection strings. See https://help.monsterasp.net/databases/mssql/remote-access and https://help.monsterasp.net/databases/mssql/secure-connection.
2. Configure the seven-email allowlist in the site's environment as Security__AllowedLoginEmails__0 through Security__AllowedLoginEmails__6, using the exact seven addresses below. The application refuses to start in Demo/Production unless exactly seven distinct addresses are configured.
3. From the repository root, run the Seed-MonsterAsp-Demo.ps1 script for a dry run, then run it with -Apply once against the fresh database. The script prompts securely for the main user's remote connection string and a different strong password for each of the seven accounts. Password input is hidden, the seeder validates uniqueness and strength, and no password is printed or saved in the repository.
4. The seven accounts are superadmin@access.edunation.test, owner@access.edunation.test, admin@access.edunation.test, coordinator@access.edunation.test, teacher@access.edunation.test, student@access.edunation.test and guardian@access.edunation.test. SuperAdmin is global; the other six roles belong to the single Demo Academy institution. Only these seven addresses can log in or refresh a session. SuperAdmin and every institutional membership with any effective permission other than the limited `courses.read` permission require MFA; this can include Teacher or custom roles when their assigned permissions are sensitive. Keep all seven passwords private and share an account only with your explicit authorization.
5. After seeding, disable remote database access again. Email stays disabled in the free demo, so invitations and password-reset emails are not sent; access is limited to the seven pre-created accounts.

## 5. First-run checks

After deployment, verify:

- `https://your-site.runasp.net/` loads the React login screen.
- `/health/live` returns healthy.
- `/health/ready` returns healthy only after the hosted SQL database is reachable.
- Unknown `/api/*` paths return 404 rather than the React page.
- Refresh-token cookies are Secure and HttpOnly over HTTPS.
- Tenant isolation tests pass against the hosted database.
- The site contains only fictitious people, emails and academic records.

## 6. Current hosted demonstration status

The public EduNation demonstration is hosted at https://edunation.runasp.net. The Task 3 deployment audit records the 14 December 2026 release, 51 applied EF Core migrations, role provisioning, enabled tenant RLS policy, public HTTP smoke checks and the limitations of authenticated acceptance.

**Hosting restriction:** this guide describes MonsterASP's Free plan. The provider's Free plan is intended for development, testing, learning and evaluation; it is not approved for production workloads or processing real student personal data. Keep this deployment limited to synthetic data. Do not use it for a school's day-to-day operations or upload real student documents. Confirm the current plan and provider terms in the control panel before relying on any capability.

The application code's `Demo` environment is the intended configuration for this guide. The actual environment variable configured in the hosting control panel must be verified there; repository documentation alone cannot prove the live setting. Do not assume the hosted site is running `Production` merely because its database was previously called the production database in operational notes.

The Task 3 audit does not certify a commercial go-live: the six real demo accounts were not authenticated during that run, a full isolated database restore was not performed, and the remaining security, privacy, monitoring and recovery gates are tracked in [production-readiness-checklist.md](production-readiness-checklist.md).
