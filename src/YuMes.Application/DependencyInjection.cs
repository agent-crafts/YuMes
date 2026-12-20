using YuMes.Agentic.Mcp.Authentication;
using YuMes.Application.Tools;
using YuMes.Application.McpServers;
using YuMes.Agentic.Mcp;
using YuMes.Application.Tools.Native.AgentManagement;
using Microsoft.Extensions.DependencyInjection;
using YuMes.Domain.Services;
using YuMes.Application.Services;
using YuMes.Agentic.Tools;
using YuMes.Application.Tools.Native;
using YuMes.Application.Tools.Native.Commands;
using YuMes.Application.Tools.Native.Queries;
using YuMes.Application.McpServers.Commands;
using YuMes.Application.McpServers.Queries;
using YuMes.Application.Tools.Mcp.Commands;
using YuMes.Application.Tools.Mcp.Queries;
using YuMes.Application.Agents.Commands;
using YuMes.Application.Agents.Queries;
using YuMes.Application.TeamDirectory.Queries;
using YuMes.Application.TeamDirectory.Commands;
using YuMes.Application.Departments.Commands;
using YuMes.Application.Departments.Queries;
using YuMes.Application.Users.Commands;
using YuMes.Application.Users.Queries;

using YuMes.Application.ProjectMcpServers;
using YuMes.Application.Projects.Commands;
using YuMes.Application.Projects.Queries;

namespace YuMes.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services) =>
        services.AddSingleton<IConfigService, ConfigService>()
            .AddScoped<ResolveGoogleUserHandler>().AddScoped<ListUsersHandler>().AddScoped<UpdateUserAccessHandler>()
            .AddScoped<ListAgentsHandler>().AddScoped<GetAgentHandler>().AddScoped<RunAgentPlaygroundHandler>()
            .AddScoped<IFunctionProvider, ListEngineeringAgentsTool>()
            .AddScoped<AuthorizedToolProvider>()
            .AddScoped<IMcpCredentialProvider, StoredMcpCredentialProvider>()
            .AddScoped<NativeToolDefinitions>()
            .AddScoped<DiscoverNativeToolsHandler>()
            .AddScoped<RegisterNativeToolsHandler>()
            .AddScoped<ListMcpServersHandler>()
            .AddScoped<ListMcpServerToolDetailsHandler>()
            .AddScoped<YuMes.Application.Tools.Queries.ListToolsHandler>()
            .AddScoped<YuMes.Application.Tools.Queries.GetToolHandler>()
            .AddScoped<YuMes.Application.Tools.Commands.SetToolPermissionsHandler>()
            .AddScoped<YuMes.Application.Tools.Commands.SetToolUserPermissionsHandler>()
            .AddScoped<YuMes.Application.Tools.Commands.ManageToolHandler>()
            .AddScoped<YuMes.Application.Tools.Commands.RenameToolHandler>()
            .AddScoped<CreateAgentHandler>().AddScoped<UpdateAgentHandler>().AddScoped<DeleteAgentHandler>().AddScoped<SetAgentStatusHandler>()
            .AddScoped<AddAgentDraftHandler>().AddScoped<UpdateAgentDraftHandler>().AddScoped<ActivateAgentVersionHandler>()
            .AddScoped<ListTeamDirectoryHandler>()
            .AddScoped<CreateTeamMemberHandler>().AddScoped<UpdateTeamMemberHandler>().AddScoped<DeleteTeamMemberHandler>()
            .AddScoped<ListDepartmentsHandler>().AddScoped<CreateDepartmentHandler>().AddScoped<UpdateDepartmentHandler>().AddScoped<DeleteDepartmentHandler>()
            .AddScoped<YuMes.Application.ProjectMcpServers.Helpers.ProjectMcpAccess>()
            .AddScoped<ProjectMcpServerHandler>().AddScoped<ProjectMcpServerCredentialHandler>()
            .AddScoped<CreateProjectHandler>().AddScoped<UpdateProjectHandler>().AddScoped<DeleteProjectHandler>().AddScoped<AssignProjectMemberHandler>().AddScoped<RemoveProjectMemberHandler>().AddScoped<ListProjectsHandler>().AddScoped<ListAssignedProjectsHandler>().AddScoped<GetProjectHandler>().AddScoped<ListProjectMembersHandler>().AddScoped<CheckProjectManagementHandler>();
}