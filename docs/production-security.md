# Production security checklist

Hosting is not selected. Complete and verify these controls before production deployment.

- Supply database credentials, Google client secret and model API keys through protected deployment configuration; never commit secrets.
- Persist ASP.NET Core Data Protection keys across restarts and deployments, restrict access, protect keys at rest and share the key ring only among instances of the same application and environment.
- Configure HTTPS, trusted reverse proxies and forwarded headers for the selected hosting environment. Verify HSTS and secure authentication cookies.
- Verify authenticated responses are not cached by browsers or intermediaries.
- Bundle pinned rich-content dependencies locally and validate a restrictive Content Security Policy without breaking rendering.
- Verify production logs and telemetry exclude credentials and sensitive execution payloads.
- Validate database backups, restore procedures and least-privilege database access.

These are deployment acceptance requirements, not evidence that a production environment has been configured.
