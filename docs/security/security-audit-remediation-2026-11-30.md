# EduNation — Security audit and remediation

> **Nota histórica:** este informe documenta remediaciones y pruebas locales del 30-11-2026. No acredita el estado actual del hosting ni sustituye las auditorías posteriores de despliegue y preparación para producción. Consulta [la auditoría de la Tarea 3](../audits/EduNation-task3-deployment-2026-12-14.md) y la [lista de preparación](../deployment/production-readiness-checklist.md) para el estado vigente.


**Date:** 2026-11-30
**Scope:** Development repository and local SQL Server database `EduNation`.

## Remediations completed

1. **Role escalation:** assigning the `Admin` role now requires the acting member to be an existing `Owner` or an authorized `SuperAdmin`. Student, Teacher and Guardian account types cannot be promoted to `Admin` or `Owner`.
2. **Stable account classification:** `UserInstitutions.AccountType` now stores `Staff`, `Student`, `Teacher` or `Guardian` independently of mutable authorization roles. Existing memberships were backfilled using their legacy role and institution-linked records. Permission authorization uses this stable classification, so custom roles cannot elevate learner or guardian accounts.
3. **MFA for custom roles:** MFA is required for SuperAdmin and for institutional memberships with any effective permission beyond the limited `courses.read` permission. MFA setup uses the selected institution scope. The login UI preserves that scope through setup and verification.
4. **Session invalidation and scope:** role-permission changes invalidate affected security stamps and refresh tokens; enabling MFA invalidates prior sessions. Refresh tokens are now bound to their institution. Cross-institution refresh is rejected, and legacy unscoped tokens cannot be upgraded into a sensitive membership without a fresh MFA login. Switching into a sensitive institution requires a fresh login for that institution. Existing sessions for sensitive memberships and SuperAdmin were invalidated during migration.
5. **Privacy export:** the export now includes guardian profile/relationship metadata, student financial records, notifications, audit activity and relevant document metadata. Guardian exports do not disclose linked students' academic or financial records.
6. **Audit data minimization:** new audit snapshots redact student/teacher/guardian first and last names. Privacy exports redact those fields from historical snapshots, and a data migration redacted existing audit rows.

## SQL Server migrations applied

- `20261130220452_AddInstitutionMemberAccountType`
- `20261130221400_AddRefreshTokenInstitutionScope`
- `20261130221418_EnforceMfaForSensitiveInstitutionSessions`
- `20261130222405_RedactHistoricalAuditPersonalNames`

These migrations were applied to the local development database only. No production database or cloud environment was changed.

## Verification

Verification results:

- Backend solution tests: 365 passed, 0 skipped, 0 failed (365 total), including all seven SQL Server integration tests.
- SQL Server integration tests ran against a disposable local restore named `EduNation_Test`; the original `EduNation` database was not used for test writes.
- RLS and application-principal test connections used `Pooling=False` so sessions invalidated by expected block-predicate violations are not returned to the pool. The dedicated session-context test used pooling enabled and verified tenant context reset across reused physical connections.
- Frontend tests: 68 passed across 18 test files.
- Frontend lint: 0 warnings and 0 errors.
- Frontend production build: successful.
- npm audit: 0 vulnerabilities.
- NuGet vulnerability audit: no vulnerable packages in the configured sources.
- EF Core model: no pending model changes after migrations.
- SQL Server: `TenantIsolationPolicy` enabled with 180 predicates; `edunation_app` is not `sysadmin` or `db_owner`, cannot read migration history, alter student tables, or update audit/payment records.
- No active refresh tokens remain for users currently assigned sensitive permissions or SuperAdmin.

## Remaining production gates

- Repeat the complete SQL Server integration suite against the staging database before release; the local disposable-database run does not replace staging validation.
- The `UserInstitutions` table has no SQL Server RLS predicate. It is queried by the authentication flow to discover a user's memberships across institutions; its access pattern needs a dedicated design before adding RLS without breaking login. Continue enforcing explicit user/institution scoping and include this in the SQL Server security test plan.
- Complete an independent penetration test and security review before storing real student data.
- Complete legal/privacy review, institutional data-processing terms, and approved retention/deletion procedures.
- Validate backup restoration, certificate/Data Protection recovery, production RPO/RTO, monitoring and incident response in an independent environment.
- Configure and verify production hosting, TLS, secrets, email delivery and edge/API rate limiting before go-live.

## Repository state

Changes remain local and uncommitted. No push or deployment was performed. The pre-existing untracked `edunation-login-check.png` was preserved.

**Conclusion:** the identified application-level authorization, MFA, refresh-session and privacy-export findings have been remediated in development. EduNation is not yet approved for production use until the remaining production gates above are completed.
