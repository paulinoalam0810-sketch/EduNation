# EduNation production-readiness checklist

This checklist tracks the remaining production-readiness work for the existing EduNation deployment. Do not provision paid resources, change production configuration, or release schema/code changes without explicit approval.

## 1. Hosting and network

- [x] Initial hosting is deployed on MonsterASP at https://edunation.runasp.net. Confirm the exact hosting plan, runtime limits, backup capabilities and support terms in the provider panel before relying on them.
- [ ] Provision production and staging separately.
- [ ] Configure the public EduNation domain and HTTPS certificate.
- [ ] Configure trusted reverse proxies and forwarded headers; never trust arbitrary forwarded headers.
- [ ] Configure distributed edge/API-gateway rate limits for multi-instance deployments; application limits are per instance.
- [ ] Restrict inbound database access to the application and migration identities.
- [ ] Keep the frontend and API same-origin where practical; otherwise define and test an explicit CORS allowlist.
- [ ] Configure AllowedHosts with exact production hostnames.
- [ ] Confirm /health/live and /health/ready are used by the platform for liveness and readiness.

## 2. Secrets and identity

- [ ] Store production secrets in Azure Key Vault or the selected platform secret store; never in JSON files, source control or container images.
- [ ] Generate a unique production JWT signing key of at least 256 bits, and set explicit issuer and audience values.
- [ ] Use the dedicated edunation_app SQL principal for runtime access and a separate privileged identity for migrations.
- [ ] Verify the runtime SQL principal has only the permissions required by the application.
- [ ] Configure a persistent Data Protection key ring outside the application directory and share it across API instances.
- [ ] Install the active Data Protection certificate and required decryption certificates for the API service identity.
- [ ] Store recoverable certificate private keys separately from the live host and encrypted backups; test certificate and key-ring restoration.
- [ ] Configure the production email provider only after its credentials and domain authentication are ready.

## 3. Database and release migrations

- [ ] Provision a production SQL Server/Azure SQL database with encryption in transit and certificate validation enabled.
- [ ] Take and verify a pre-deployment backup.
- [ ] Review generated EF Core migrations and SQL security-policy changes.
- [ ] Apply migrations through a controlled deployment step; never run schema migrations automatically during API startup.
- [ ] Run the least-privilege SQL principal configuration and verification.
- [ ] Confirm SQL Server Row-Level Security, session context, tenant isolation and cross-tenant write blocking.
- [ ] Run the complete backend test suite against a disposable SQL Server before release.
- [ ] Prepare and test a rollback/forward-fix procedure for application and schema changes.

## 4. Backups and disaster recovery

- [ ] Define business-approved recovery point objective (RPO) and recovery time objective (RTO).
- [ ] Define full, differential and transaction-log backup frequency based on the selected SQL recovery model.
- [ ] Store encrypted backups in an independent offsite location with restricted access and retention controls.
- [ ] Monitor backup completion and alert on missed or failed backups.
- [ ] Perform a restore drill into an isolated database before go-live and on a recurring schedule.
- [ ] Verify recovery of the Data Protection key ring and every certificate private key required to decrypt it.

The current PC backup tasks are development safeguards. They depend on an interactive Windows session and OneDrive synchronization, and are not a substitute for independent production disaster recovery.

## 5. Application security

- [ ] Review the production configuration against production-configuration.md.
- [ ] Verify MFA enforcement for SuperAdmin and every institutional membership with sensitive permissions, including custom roles.
- [ ] Verify short-lived access tokens, refresh-token rotation, revocation and cookie security.
- [ ] Verify role permissions against the active institution membership and approved guardian/teacher relationships.
- [ ] Re-run dependency audits, SQL Server integration tests and the full frontend test/lint/build pipeline.
- [ ] Complete an independent security review and penetration test before storing real student data.
- [ ] Review privacy notices, data retention, deletion/export processes and institution data-processing agreements.

## 6. Operations and support

- [ ] Centralize application logs and metrics without logging passwords, access/refresh tokens, certificate material or unnecessary student data.
- [ ] Configure alerts for API availability, database connectivity, failed email delivery, backup failures and repeated authentication failures.
- [ ] Configure SMTP SPF, DKIM and DMARC for the production sending domain.
- [ ] Define incident response, security contact, support ownership and escalation procedures.
- [ ] Define maintenance windows, release notes and customer communication procedures.

## 7. Go-live acceptance

- [ ] Staging environment deployed and smoke-tested with representative institutional roles.
- [ ] Tenant isolation, authorization and finance immutability verified in staging.
- [ ] Backup restore and Data Protection recovery drills passed.
- [ ] Production secrets, TLS, email and domain configuration independently reviewed.
- [ ] Business owner approves RPO/RTO, privacy/legal documents, support process and go-live date.
- [ ] Explicit approval received before provisioning production resources or deploying.

## Current boundary

EduNation is currently deployed at https://edunation.runasp.net. On 2026-12-03, the public homepage, /health/live and /health/ready returned HTTP 200; unauthenticated /api/auth/me and /api/students returned the expected HTTP 401. These checks confirm availability, not full functional or security acceptance. The production migration history and schema have not yet been directly inspected. Before declaring full go-live readiness, verify migration history and schema using a dedicated migration/read-only identity, confirm production role flows, and complete backup/restore, Data Protection recovery, operational monitoring, privacy/legal review and independent security testing. Do not apply migrations or deploy releases until the production backup is verified and the release is explicitly approved.
