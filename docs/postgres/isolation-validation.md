# Database isolation validation

The product owner removed YuMes.Infrastructure.Tests. Remaining unit tests do not establish PostgreSQL behavior. Before deployment, validate on a disposable PostgreSQL database:

- Apply the migration chain and check the EF Core snapshot for pending model changes. Check upgrade compatibility with any previously applied migration history; do not reset an existing database.
- Verify project-agent tool uniqueness, foreign keys, cascade behavior and disabled-by-default authorization.
- Verify cross-project and cross-agent isolation, global assignment and role revocation, and MCP integration and credential isolation using real repository queries.
- Verify conversation ownership, version pinning, message ordering, transactional persistence, concurrency and rollback.

These checks are not covered by the remaining unit-only CI and must not be reported as passed without execution.
