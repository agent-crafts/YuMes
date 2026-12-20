# Project integrations

Project managers assigned to a project and workspace owners can open Integrations from the project profile. Each integration profile stores activation and non-secret JSON string settings for that project. The workspace owner manages the shared MCP endpoint, authentication type and tool catalog in Agent Studio. Credentials and expiration are stored separately for each project in `ProjectMcpServer`.

An MCP tool is available to an agent only when the server and the project integration are enabled and the existing agent and user permissions allow the tool. A run without a selected project cannot use MCP tools. Native tool authorization is unchanged.

Project settings are currently stored as a string-valued JSON object. Integration-specific validation and consumption of settings by tools remain future work. Do not store credentials in project settings. Credentials are protected using the project, server and endpoint as the protection purpose. Changing the shared endpoint or authentication type clears project credentials and disables the affected project connections.

The `AddProjectMcpServers` migration creates `project_mcp_servers` with project credentials and expiration columns. The initial MCP server migration creates the shared catalog with `is_active`. These migrations target a fresh database.

Review and apply the migrations to the intended database through the documented deployment process.
