# YuMes PostgreSQL migrations

Run these PowerShell commands from the solution root. In Development, YuMes.Web uses the password-free `ConnectionStrings:YuMes` entry in `appsettings.Development.json`. Supply the password through a PostgreSQL password file, or override the full connection string with .NET user secrets. In other environments configure `ConnectionStrings__YuMes` through deployment configuration. The MVC homepage does not require a database; database operations do. The app never migrates a database automatically.

```powershell
dotnet tool restore
$env:ASPNETCORE_ENVIRONMENT = 'Development'
# The local login role must exist and have migration privileges on the yumes database.
# An existing ConnectionStrings__YuMes environment variable overrides appsettings and user secrets.

# Review SQL without changing the database.
dotnet ef migrations script --idempotent --project src/YuMes.Infrastructure --startup-project src/YuMes.Web

# Only after verifying the target database and credentials:
dotnet ef database update --project src/YuMes.Infrastructure --startup-project src/YuMes.Web
```

The eleven fresh-database migrations run in order: `initUsers`, `initDepartments`, `initMcpServers`, `initProject`, `initProjectMcpServer`, `initTools`, `initToolPermissions`, `initProjectTools`, `initAgent`, `initProjectAgents`, and `initTeamMembers`. Each creates its final schema directly; no data backfill or legacy conversion is required.

`initUsers` creates `users` with an application-generated UUID, a case-sensitive unique Google subject, profile fields, role, account activation, audit fields and UTC timestamps. User roles are Owner = 0, Member = 1 and Project Manager = 2. Email is not the identity key. This migration does not seed users, configure Google login, or create PostgreSQL credentials.

`initDepartments` creates the empty `departments` catalog, with its existing name, description, activation and audit fields. Team member foreign keys to departments are created later by `initTeamMembers`.

`initMcpServers` creates the MCP server table with its current authentication, activation, icon and audit fields. It does not connect to servers, import tools, or insert server data.

`initProject` creates projects and project membership, including the designated manager reference and project role constraint (User = 1, Project Manager = 2). `initProjectMcpServer` creates the project-to-server configuration with project-specific credentials and expiration.

`initTools` creates the shared `tools` catalog and the MCP tool association table. The `tools` table has native and MCP schema constraints but no status column; it starts empty.

`initToolPermissions` creates the empty `tool_permissions` table, with a cascading foreign key to the tool catalog, a unique `(tool_id, role)` index and the existing user-role check constraint. It does not grant any permissions or affect project availability.

`initAgent` creates agents, agent versions and agent-tool assignments for **Agent Studio**. `initTeamMembers` remains the final initialization migration and creates only team members. Agent roles use the current IDs: Product Manager = 8, UX/UI Designer = 9, Software Engineer = 10, QA Engineer = 11, DevOps Engineer = 12 and Security Analyst = 13. Agent role values are validated by the domain; the database does not constrain role IDs. The tables start empty.

Agents use `is_active` for soft deletion (false hides the record and its versions); project availability lives in `project_agents` created by `initProjectAgents`, with Active = 0 and Disabled = 1. Missing assignments are disabled, even for owners; the same catalog agent may be enabled in one project and disabled in another. Version publication does not require a project grant; version statuses are Draft = 0, Active = 1 and Archived = 2. New agent versions require a configured model before activation.

For local Users page fixtures, run `scripts/postgresql/seed-users-view.sql` in pgAdmin or psql. It seeds 20 synthetic accounts: 2 active Owners, 14 active Members, and 4 inactive Members. Reruns skip existing subjects. Sign in as an existing real Owner to view them; the fixtures are not Google credentials.

For local **Agent Studio → Agents** fixtures, run `scripts/postgresql/seed-agents-view.sql` in pgAdmin or psql after applying all migrations. It adds nine demo agents across all six roles, including eight visible catalog agents (disabled until explicitly enabled for a project), one soft-deleted agent, and draft, active, and archived versions spanning the preceding year. It uses synthetic model identifiers and skips existing fixture records on reruns.

`initProjectTools` creates the empty `project_tools` table with unique `(project_id, tool_id)`, UUID foreign keys and status (Active = 0, Disabled = 1). Missing project assignments are disabled, new imports and registrations grant no access, and agent/user permissions and enabled MCP integration checks still apply. Native re-registration clears old project assignments. Its downgrade drops only the association table.

This baseline is intended for an empty database. Databases created using the superseded migration chain are not compatible with this baseline; recreate only disposable development databases. Do not apply it over an existing shared or production database.

The team directory uses the linked agent name; the schema does not include the retired `team_members.job_title` column.

Server registration stores shared configuration without discovering tools or saving credentials. Project integration profiles manage credentials, while connection testing and tool import remain separate actions.
