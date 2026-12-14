# Production configuration

EduNation uses separate configuration for Development, Demo and Production. This document describes the stricter Production configuration. The public MonsterASP Free deployment is documented separately in [monsterasp-demo.md](monsterasp-demo.md) and must remain a synthetic-data demonstration, not a production workload.

## Development

- The local SQL Server connection string lives in `appsettings.Development.json`.
- The SQL password, JWT signing key, bootstrap key and any SMTP credentials belong in .NET User Secrets.
- SMTP delivery is disabled by default. Configuring SMTP credentials does not enable delivery.
- Keep `ASPNETCORE_ENVIRONMENT=Development` for local work.

## Production

Set `ASPNETCORE_ENVIRONMENT=Production` and provide configuration through the deployment platform's secret/environment-variable store. Do not put production secrets in JSON files or commit them.

Required settings:

| Environment variable | Purpose |
|---|---|
| `ConnectionStrings__DefaultConnection` | SQL Server connection using the dedicated `edunation_app` login; use a secret-managed password, `Encrypt=True`, and `TrustServerCertificate=False`. |
| `Jwt__Key` | Random signing key containing at least 256 bits. |
| `Jwt__Issuer` | Exact issuer used by issued access tokens. |
| `Jwt__Audience` | Exact audience used by issued access tokens. |
| `AllowedHosts` | Explicit semicolon-separated host allowlist; never use `*`. |
| `Features__FinanceEnabled` (optional) | Leave unset or set to `false` while Finance is out of scope. The application defaults this feature to enabled only in `Testing`; an explicit `true` overrides that default in any environment, including Production. Do not set it to `true` without a separately approved release.
| `App__PublicBaseUrl` | Public HTTPS base URL, without a trailing slash where possible. |
| `DataProtection__KeysPath` | Absolute, persistent path outside the application directory, shared by all API instances that must decrypt the same protected payloads. |
| `DataProtection__CertificateThumbprint` | Thumbprint of a certificate with an accessible private key in the service account's Current User\My certificate store. |
| `DataProtection__DecryptionCertificateThumbprints__0` (optional; repeat with `__1`, `__2`, etc.) | Previous certificate thumbprints whose private keys must remain available to decrypt older key-ring entries during certificate rotation. |

The Data Protection directory and its certificate/private key must be backed up and access-restricted. Losing the key ring can invalidate protected outbox payloads and authentication-related protected data.

### Key-ring storage and permissions

- Use a durable volume, not an ephemeral container filesystem. Every API instance that shares protected payloads must use the same key ring and the same application name (EduNation).
- The configured path must be absolute and outside the deployed application directory.
- Grant the API service identity read, write, and modify access to the key-ring directory. Restrict access to that identity, the operating-system service account, and administrators. Do not grant access to general users or unrelated application identities.
- On Windows, protect the directory with an explicit NTFS ACL for the service identity. On Linux, use a dedicated service-owned directory with restrictive permissions (normally mode 0700 and files mode 0600).
- Back up the complete key-ring directory and every certificate private key needed to decrypt it. Store backups encrypted and separately from the live host. A key-ring-only backup is insufficient if its protecting certificate is lost.
- Test restoration periodically in an isolated environment. Confirm the restored application can unprotect a known test payload before relying on the backup.

### Certificate rotation

The active certificate encrypts newly generated Data Protection keys. To rotate it without losing access to existing keys:

1. Install the new certificate, including its private key, in the API service identity's CurrentUser\My store on every instance.
2. Keep the old certificate and private key installed and accessible.
3. Set DataProtection__CertificateThumbprint to the new certificate's thumbprint.
4. Add each previous certificate thumbprint to DataProtection__DecryptionCertificateThumbprints__0, __1, and so on. These certificates are used only to decrypt older key-ring entries; the active certificate encrypts new entries.
5. Deploy the same active and decryption certificate configuration to every instance, then restart the instances in a coordinated rollout.
6. Keep old private keys available in the key ring and its backups for as long as any retained Data Protection key encrypted by them may be needed. Remove an old decryption certificate only after the corresponding protected keys and payloads have safely expired or been retired, and a restore test confirms the remaining ring is readable.

Never overwrite or delete old key-ring XML files as part of rotation. Never export private keys to an unencrypted location. Do not log certificate thumbprints or private-key material.

## Email delivery

Email delivery is deliberately disabled by default in every environment. SMTP credentials alone do not start the background worker or send messages.

To enable delivery intentionally in Production, set:

- `Email__Smtp__Enabled=true`
- `Email__Smtp__Host`
- `Email__Smtp__Port` (normally 587)
- `Email__Smtp__From`
- `Email__Smtp__EnableSsl=true`
- `Email__Smtp__Username` and `Email__Smtp__Password` together when the provider requires authentication.

The API validates the SMTP settings before starting the worker. Do not enable delivery in Development unless a dedicated test SMTP provider has been configured.

## Request rate limits

The API applies in-memory, per-instance fixed-window limits to authentication, invitation acceptance, first-time administrator bootstrap, document uploads, and personal-data exports. The current document-upload limit is five requests per IP per minute; personal-data exports are limited to three requests per IP per five minutes. Requests rejected by a limit receive HTTP 429.

These limits are an application-level safeguard, not a distributed quota. When running multiple API instances, configure equivalent or stricter limits at the trusted edge (API gateway/WAF) or use a shared distributed limiter. Configure forwarded headers only for explicitly trusted proxies so client IP partitioning cannot be spoofed. Do not expose the API directly while relying on forwarded client-IP headers from arbitrary sources.
## Health checks

The API exposes two anonymous health endpoints with intentionally minimal responses:

- `GET /health/live`: process liveness only; it does not query dependencies.
- `GET /health/ready`: verifies that the configured SQL database accepts connections. A failed check returns HTTP 503 with a generic status and does not expose connection details.

Use `/health/live` for container/process liveness and `/health/ready` for load-balancer readiness. Do not expose database diagnostics, connection strings or exception details through health responses.

## Deployment safety

- Do not use Development User Secrets as a production secret store.
- Do not run schema migrations automatically during API startup.
- Apply migrations through a controlled deployment step using a separate privileged migration identity.
- Keep production SQL TLS certificate validation enabled.
- Configure host-level HTTPS termination and forwarding only for trusted proxies.
- Do not expose the OpenAPI document in Production.
