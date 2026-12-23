using Mediator;
using YuMes.Application.ProjectAgents.Helpers;
using YuMes.Application.Tools.Commands;
using YuMes.Domain.Enums;
using YuMes.Domain.Extensions;
using YuMes.Domain.Repositories;
using YuMes.Domain.Services;

namespace YuMes.Application.ProjectAgents.Commands;

public enum ProjectAgentToolAction
{
    Assign,
    Remove,
    Enable,
    Disable
}

public sealed record ManageProjectAgentToolCommand(
    Guid ProjectId,
    Guid AgentId,
    Guid ToolId,
    ProjectAgentToolAction Action,
    string? ConfirmationName = null) : ICommand<ToolManagementResult>;

public sealed class ManageProjectAgentToolHandler(
    IApplicationContext context,
    IUserRepository users,
    IProjectRepository projects,
    IProjectAgentRepository projectAgents,
    IToolRepository tools,
    IMcpToolRepository remoteTools,
    IMcpServerRepository servers,
    IProjectMcpServerRepository integrations,
    IUnitOfWork work)
    : ICommandHandler<ManageProjectAgentToolCommand, ToolManagementResult>
{
    public async ValueTask<ToolManagementResult> Handle(
        ManageProjectAgentToolCommand command,
        CancellationToken token)
    {
        if (!Enum.IsDefined(command.Action) || command.ToolId == Guid.Empty)
        {
            return ToolManagementResult.Invalid;
        }

        return await work.ExecuteAsync(
            async ct =>
            {
                if (!await ProjectVersionAccess.CanManageAsync(command.ProjectId, context, users, projects, ct))
                {
                    return ToolManagementResult.Forbidden;
                }

                var agent = await projectAgents.GetTrackedAsync(command.ProjectId, command.AgentId, ct);

                if (agent is null || agent.Versions.Count == 0)
                {
                    return ToolManagementResult.NotFound;
                }

                var assignment = agent.Tools.SingleOrDefault(tool => tool.ToolId == command.ToolId);

                if (command.Action != ProjectAgentToolAction.Assign)
                {
                    var confirmedTool = await tools.GetByIdAsync(command.ToolId, ct);

                    if (confirmedTool is null)
                    {
                        return ToolManagementResult.NotFound;
                    }

                    if (!string.Equals(confirmedTool.DisplayName, command.ConfirmationName, StringComparison.Ordinal))
                    {
                        return ToolManagementResult.Invalid;
                    }
                }

                if (command.Action == ProjectAgentToolAction.Remove)
                {
                    if (assignment is not null)
                    {
                        agent.RemoveTool(command.ToolId);
                    }

                    return ToolManagementResult.Saved;
                }

                if (command.Action == ProjectAgentToolAction.Disable)
                {
                    if (assignment is null)
                    {
                        return ToolManagementResult.NotFound;
                    }

                    agent.SetToolStatus(command.ToolId, false);
                    return ToolManagementResult.Saved;
                }

                var tool = await tools.GetByIdAsync(command.ToolId, ct);

                if (tool is null || !tool.IsActive)
                {
                    return ToolManagementResult.NotFound;
                }

                if (command.Action == ProjectAgentToolAction.Assign)
                {
                    if (assignment is null)
                    {
                        agent.AssignTool(tool.Id);
                    }

                    return ToolManagementResult.Saved;
                }

                if (assignment is null)
                {
                    return ToolManagementResult.NotFound;
                }

                if (tool.Type == ToolType.Mcp)
                {
                    var remote = await remoteTools.GetByToolIdAsync(tool.Id, ct);

                    if (remote is null)
                    {
                        return ToolManagementResult.NotFound;
                    }

                    var server = await servers.GetByIdAsync(remote.McpServerId, ct);

                    if (server is null || !server.IsActive)
                    {
                        return ToolManagementResult.Invalid;
                    }

                    var integration = await integrations.GetAsync(command.ProjectId, remote.McpServerId, ct);

                    if (integration is null || !integration.IsEnabled)
                    {
                        return ToolManagementResult.Invalid;
                    }
                }

                agent.SetToolStatus(tool.Id, true);
                return ToolManagementResult.Saved;
            },
            ToolManagementResult.Saved,
            _ => ToolManagementResult.Conflict,
            token);
    }
}
