# EduNation automation scripts

## Public demo account smoke test

Run from PowerShell on the development workstation:

```powershell
.\scripts\Verify-MonsterAsp-AccessAccounts.ps1
```

The script reads the seven official demo credentials from the private
`EduNation-Demo-Access-Credentials.txt` file in the current user's Documents
folder. It does not print passwords or authentication tokens. It sends one
login request per role to the public MonsterASP deployment and, when a session
token is issued, checks `GET /api/auth/me` for the expected role and demo
institution.

For the five privileged roles (SuperAdmin, Owner, Admin, Coordinator and
Teacher), the expected first response is an MFA challenge. This smoke test
confirms the password and account gate, not the TOTP itself. Student and
Guardian accounts should complete login directly.

The script is read-only with respect to EduNation data: it does not create
accounts, change passwords, reset MFA, alter memberships, or modify academic
or financial records. Stop if the authentication rate limit is reached.

## Local Playwright E2E suite

`Run-AllRoleE2E.ps1`, `Run-AdministrativeMfaE2E.ps1` and
`Run-AdminUiAccessE2E.ps1` are local development/test automation. They use
the isolated local `EduNationE2E` database and synthetic `@edunation.test`
identities created by the local test seeder. Those addresses are intentionally
different from the seven public `@access.edunation.test` accounts. Do not
replace local test identities with production account addresses or point these
scripts at the production database.

The local MFA E2E scripts reset MFA only for their local synthetic accounts.
Never use them to reset MFA for the public demo accounts.

## SuperAdmin-authorized Teacher MFA recovery

`Reset-Teacher-Mfa-Through-SuperAdmin.ps1` is a one-account production recovery
workflow for the public Demo Academy Teacher account. It requires the existing
SuperAdmin password and current SuperAdmin TOTP from the workstation's encrypted
DPAPI vault. It calls the dedicated SuperAdmin endpoint, then lets Teacher enroll
its own authenticator using the existing password. It verifies the resulting
Teacher role and active institution through `/api/auth/me`, and stores the new
TOTP secret and recovery codes in the same Windows-user encrypted vault.

Run only after the API release containing `POST /api/superadmin/mfa/teacher-reset`
has been deployed and health checks pass:

```powershell
.\scripts\Reset-Teacher-Mfa-Through-SuperAdmin.ps1
```

The script does not change Teacher's password, role, memberships or permissions.
It revokes prior sessions as part of the audited reset. Never run it against a
local/test database, and never print, copy into Git, or share any credentials,
authenticator secrets, recovery codes or bearer tokens.

## MonsterASP deployment safeguards

The production Git deploy is configured as **Build (.NET)** for `EduNation.API/EduNation.API.csproj`. That build does not run the React/Vite frontend build. The live `wwwroot/` folder is therefore protected in MonsterASP so an API-only publish cannot replace the existing frontend assets. The production configuration files (`appsettings.json`, `appsettings.Production.json`, `appsettings.Demo.json`) and `web.config` are also protected.

Keep these protections in place unless the deployment pipeline is deliberately updated to build and publish the React frontend and production configuration safely. Before a production deployment, create a manual MSSQL BAK and a website-file archive from the hosting panel/WebFTP. Do not restore or overwrite production data as part of a routine application publish.
