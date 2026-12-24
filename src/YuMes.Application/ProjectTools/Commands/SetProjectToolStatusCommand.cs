using Mediator;
using YuMes.Application.Projects.Helpers;
using YuMes.Domain.Services;
using YuMes.Application.Tools.Commands;
using YuMes.Domain.Entities;
using YuMes.Domain.Enums;
using YuMes.Domain.Extensions;
using YuMes.Domain.Repositories;

namespace YuMes.Application.ProjectTools.Commands;

public sealed record SetProjectToolStatusCommand(
    Guid ProjectId,
    Guid ToolId,
    ToolManagementAction Action,
    string? ConfirmationName,
    Guid? McpServerId = null,
    Guid? AgentId = null) : ICommand<ToolManagementResult>;

public sealed class SetProjectToolStatusHandler(
    IApplicationContext context,
    IUserRepository users,
    IProjectRepository projects,
    IToolRepository tools,
    IMcpToolRepository remoteTools,
    IProjectMcpServerRepository integrations,
    IProjectToolRepository projectTools,
    ProjectManagementAccess projectAccess,
    IUnitOfWork work)
    : ICommandHandler<SetProjectToolStatusCommand, ToolManagementResult>
{
    public async ValueTask<ToolManagementResult> Handle(
        SetProjectToolStatusCommand command,
        CancellationToken token)
    {
        if (command.Action is not (ToolManagementAction.Enable or ToolManagementAction.Disable))
        {
            return ToolManagementResult.Invalid;
        }

        return await work.ExecuteAsync(
            async ct =>
            {
                if (command.AgentId.HasValue)
                {
                    if (!await projectAccess.CanManageCurrentProjectAsync(command.ProjectId, ct))
                    {
                        return ToolManagementResult.ProjectChanged;
                    }
                }
                else
                {
                    var authorization = await AuthorizeProjectAsync(command.ProjectId, ct);

                    if (authorization != ToolManagementResult.Saved)
                    {
                        return authorization;
                    }
                }

                var tool = await tools.GetByIdAsync(command.ToolId, ct);

                if (command.AgentId is Guid agentId && (tool is null || !tool.IsAllowed(agentId)))
                {
                    return ToolManagementResult.AgentToolNotFound;
                }

                if (tool is null)
                {
                    return ToolManagementResult.NotFound;
                }

                if (tool.Type == ToolType.Mcp)
                {
                    var remote = await remoteTools.GetByToolIdAsync(tool.Id, ct);

                    if (remote is null || (command.McpServerId is Guid serverId && remote.McpServerId != serverId))
                    {
                        return ToolManagementResult.NotFound;
                    }

                    var integration = await integrations.GetAsync(command.ProjectId, remote.McpServerId, ct);

                    if (command.Action == ToolManagementAction.Enable && (integration is null || !integration.IsEnabled))
                    {
                        return ToolManagementResult.NotFound;
                    }
                }
                else if (command.McpServerId is not null)
                {
                    return ToolManagementResult.NotFound;
                }

                if (!string.Equals(tool.DisplayName, command.ConfirmationName, StringComparison.Ordinal))
                {
                    return ToolManagementResult.ConfirmationMismatch;
                }

                var assignment = await projectTools.GetTrackedAsync(command.ProjectId, tool.Id, ct);

                if (assignment is null)
                {
                    assignment = ProjectTool.Create(command.ProjectId, tool.Id);
                    projectTools.Add(assignment);
                }

                if (command.Action == ToolManagementAction.Enable)
                {
                    assignment.Enable();
                }
                else
                {
                    assignment.Disable();
                }

                return ToolManagementResult.Saved;
            },
            ToolManagementResult.Saved,
            _ => ToolManagementResult.Conflict,
            token);
    }

    private async Task<ToolManagementResult> AuthorizeProjectAsync(Guid projectId, CancellationToken token)
    {
        if (context.UserId is not Guid userId ||
            await users.GetByIdAsync(userId, token) is not { IsActive: true } user)
        {
            return ToolManagementResult.Forbidden;
        }

        if (user.Role != UserRole.Owner && !await projects.IsManagerAsync(projectId, userId, token))
        {
            return ToolManagementResult.Forbidden;
        }

        return await projects.GetByIdAsync(projectId, token) is null
            ? ToolManagementResult.NotFound
            : ToolManagementResult.Saved;
    }
}
