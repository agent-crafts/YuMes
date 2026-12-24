using Microsoft.Extensions.DependencyInjection;
using YuMes.Agentic.Mcp.Authentication;
using YuMes.Agentic.Tools;
using YuMes.Application.Agents.Helpers;
using YuMes.Application.McpServers;
using YuMes.Application.McpServers.Queries;
using YuMes.Application.Projects.Commands;
using YuMes.Application.Projects.Helpers;
using YuMes.Application.Projects.Queries;
using YuMes.Application.Services;
using YuMes.Application.TeamDirectory.Commands;
using YuMes.Application.TeamDirectory.Queries;
using YuMes.Application.Tools;
using YuMes.Application.Tools.Mcp.Queries;
using YuMes.Application.Tools.Native;
using YuMes.Application.Tools.Native.AgentManagement;
using YuMes.Application.Users.Commands;
using YuMes.Application.Users.Queries;
using YuMes.Domain.Services;

namespace YuMes.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services) =>
        services.AddSingleton<IConfigService, ConfigService>()
            .AddScoped<ResolveGoogleUserHandler>().AddScoped<ListUsersHandler>().AddScoped<UpdateUserAccessHandler>()
            .AddScoped<IFunctionProvider, ListEngineeringAgentsTool>()
            .AddScoped<AuthorizedToolProvider>()
            .AddScoped<AgentVersionScopeAccess>()
            .AddScoped<IMcpCredentialProvider, StoredMcpCredentialProvider>()
            .AddScoped<NativeToolDefinitions>()
            .AddScoped<ListMcpServersHandler>()
            .AddScoped<ListMcpServerToolDetailsHandler>()
            .AddScoped<ListTeamDirectoryHandler>()
            .AddScoped<CreateTeamMemberHandler>().AddScoped<UpdateTeamMemberHandler>().AddScoped<DeleteTeamMemberHandler>()
            .AddScoped<ProjectManagementAccess>()
            .AddScoped<CreateProjectHandler>().AddScoped<UpdateProjectHandler>().AddScoped<DeleteProjectHandler>().AddScoped<AssignProjectMemberHandler>().AddScoped<RemoveProjectMemberHandler>().AddScoped<ListProjectsHandler>().AddScoped<ListAssignedProjectsHandler>().AddScoped<GetProjectHandler>().AddScoped<ListProjectMembersHandler>().AddScoped<CheckProjectManagementHandler>();
}
