using Mediator;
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
    bool IsOwner,
    Guid? McpServerId = null) : ICommand<ToolManagementResult>;

public sealed class SetProjectToolStatusHandler(
    IApplicationContext context,
    IUserRepository users,
    IProjectRepository projects,
    IToolRepository tools,
    IMcpToolRepository remoteTools,
    IProjectMcpServerRepository integrations,
    IProjectToolRepository projectTools,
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
                if (context.UserId is not Guid userId)
                {
                    return ToolManagementResult.Forbidden;
                }

                var user = await users.GetByIdAsync(userId, ct);

                if (user is null || !user.IsActive)
                {
                    return ToolManagementResult.Forbidden;
                }

                if (user.Role != UserRole.Owner && !await projects.IsManagerAsync(command.ProjectId, userId, ct))
                {
                    return ToolManagementResult.Forbidden;
                }

                if (await projects.GetByIdAsync(command.ProjectId, ct) is null)
                {
                    return ToolManagementResult.NotFound;
                }

                var tool = await tools.GetByIdAsync(command.ToolId, ct);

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
}
