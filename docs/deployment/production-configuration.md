# Production configuration

EduNation uses separate configuration for Development and Production.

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
| `App__PublicBaseUrl` | Public HTTPS base URL, without a trailing slash where possible. |
| `DataProtection__KeysPath` | Absolute, persistent path outside the application directory, shared by all API instances that must decrypt the same protected payloads. |
| `DataProtection__CertificateThumbprint` | Thumbprint of a certificate with an accessible private key in the service account's Current User\My certificate store. |

The Data Protection directory and its certificate/private key must be backed up and access-restricted. Losing the key ring can invalidate protected outbox payloads and authentication-related protected data.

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

## Deployment safety

- Do not use Development User Secrets as a production secret store.
- Do not run schema migrations automatically during API startup.
- Apply migrations through a controlled deployment step using a separate privileged migration identity.
- Keep production SQL TLS certificate validation enabled.
- Configure host-level HTTPS termination and forwarding only for trusted proxies.
- Do not expose the OpenAPI document in Production.
