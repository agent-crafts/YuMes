---
name: persistence-development
description: Implement or modify YuMes persistence using EF Core, PostgreSQL, repository implementations, entity configurations, migrations, transactional persistence and demo data.
---

# Persistence development

Follow the architecture, security and persistence policies in [AGENTS.md](../../../AGENTS.md).

## Persistence

- Use EF Core, PostgreSQL, repository contracts and `IUnitOfWork` for data access and transactional persistence.
- Use EF Plus Query Future to batch independent reads when appropriate and minimize database round trips.
- Preserve persisted data compatibility and existing enum values.
- Include reviewed EF Core migrations and model snapshots with schema changes. Never rewrite applied migrations.
- Never automatically apply migrations on startup or modify shared databases without authorization.
- Follow the [PostgreSQL demo setup](../../../docs/postgresql.md) and use synthetic data for local development.

## Implementation conventions

- Keep repository contracts in Domain and EF Core repository implementations and entity configurations in Infrastructure.
- Follow existing entity mappings, relationships and repository conventions. Keep persistence details out of application handlers and controllers.
- Review generated migrations and model snapshots for compatibility with existing data.

## Validation

Follow the repository validation guidelines in AGENTS.md. Verify affected mappings, repository behavior and transaction boundaries as applicable. Validate migrations and demo scripts against a disposable local database when needed; report actual results and limitations.
