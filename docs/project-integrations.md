# Project integrations

The designated project manager and workspace owners can open Integrations from the project profile. Project membership uses User (1) and Project Manager (2). Owners assign or transfer the single project manager through Members. A transfer changes the previous manager to User. Project roles are independent of workspace roles. Each integration profile stores activation and non-secret JSON string settings for that project. The workspace owner manages the shared MCP endpoint, authentication type and tool catalog in Agent Studio. Credentials and expiration are stored separately for each project in `ProjectMcpServer`.

An MCP tool is available to an agent only when the server and the project integration are enabled and the existing agent and user permissions allow the tool. A run without a selected project cannot use MCP tools. Native tool authorization is unchanged.

Project settings are currently stored as a string-valued JSON object. Integration-specific validation and consumption of settings by tools remain future work. Do not store credentials in project settings. Credentials are protected using the project, server and endpoint as the protection purpose. Changing the shared endpoint or authentication type clears project credentials and disables the affected project connections.

The `initProjectMcpServer` migration creates `project_mcp_servers` with project credentials and expiration columns. The initial MCP server migration creates the shared catalog with `is_active`. These migrations target a fresh database.

Review and apply the migrations to the intended database through the documented deployment process.

MCP server IsActive represents soft deletion. ProjectMcpServer.IsEnabled controls availability for each project. Deleting a shared integration removes it from the available catalog and prevents tool use across projects.
