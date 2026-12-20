# Project integrations

Project managers assigned to a project and workspace owners can open Integrations from the project profile. Each integration profile stores activation and non-secret JSON string settings for that project. The workspace owner manages the shared MCP endpoint, credentials and tool catalog in Agent Studio.

An MCP tool is available to an agent only when the server and the project integration are enabled and the existing agent and user permissions allow the tool. A run without a selected project cannot use MCP tools. Native tool authorization is unchanged.

Project settings are currently stored as a string-valued JSON object. Integration-specific validation and consumption of settings by tools remain future work. Do not store credentials in project settings. Shared MCP credentials retain their existing storage and lifecycle.

The additive migration creates `project_integrations`. Existing projects have no enabled integrations until explicitly configured. Review and apply the migration to the intended database through the documented deployment process.
