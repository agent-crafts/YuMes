using Mediator;
using YuMes.Application.Projects.Helpers;
using YuMes.Application.Tools.Commands;
using YuMes.Domain.Entities;
using YuMes.Domain.Enums;
using YuMes.Domain.Extensions;
using YuMes.Domain.Repositories;

namespace YuMes.Application.ProjectAgentTools.Commands;

public sealed record SetProjectAgentToolStatusCommand(
    Guid ProjectAgentId,
    Guid ToolId,
    ToolManagementAction Action,
    string? ConfirmationName,
    Guid? ProjectId = null,
    Guid? AgentId = null) : ICommand<ToolManagementResult>;

public sealed class SetProjectAgentToolStatusHandler(
    IProjectAgentRepository agents,
    IToolRepository tools,
    IMcpToolRepository remoteTools,
    IProjectMcpServerRepository integrations,
    IProjectAgentToolRepository assignments,
    ProjectManagementAccess access,
    IUnitOfWork work)
    : ICommandHandler<SetProjectAgentToolStatusCommand, ToolManagementResult>
{
    public async ValueTask<ToolManagementResult> Handle(
        SetProjectAgentToolStatusCommand command,
        CancellationToken token)
    {
        if (command.Action is not (ToolManagementAction.Enable or ToolManagementAction.Disable))
        {
            return ToolManagementResult.Invalid;
        }

        return await work.ExecuteAsync(async ct =>
        {
            var explicitScope = command.ProjectId.HasValue || command.AgentId.HasValue;
            if (explicitScope && (command.ProjectId is not Guid projectId || command.AgentId is not Guid ||
                await access.GetAsync(projectId, ct) is null))
            {
                return ToolManagementResult.ProjectChanged;
            }

            var agent = explicitScope
                ? await agents.GetTrackedAsync(command.ProjectId!.Value, command.AgentId!.Value, ct)
                : await agents.GetByIdAsync(command.ProjectAgentId, ct);
            if (agent is null || (!explicitScope && !await access.CanManageCurrentProjectAsync(agent.ProjectId, ct)))
            {
                return ToolManagementResult.ProjectChanged;
            }

            var tool = await tools.GetByIdAsync(command.ToolId, ct);
            if (tool is null || !tool.IsAllowed(agent.AgentId))
            {
                return ToolManagementResult.AgentToolNotFound;
            }

            if (tool.Type == ToolType.Mcp && command.Action == ToolManagementAction.Enable)
            {
                var remote = await remoteTools.GetByToolIdAsync(tool.Id, ct);
                if (remote is null ||
                    await integrations.GetAsync(agent.ProjectId, remote.McpServerId, ct) is not { IsEnabled: true })
                {
                    return ToolManagementResult.NotFound;
                }
            }

            if (!string.Equals(tool.DisplayName, command.ConfirmationName, StringComparison.Ordinal))
            {
                return ToolManagementResult.ConfirmationMismatch;
            }

            var assignment = await assignments.GetTrackedAsync(agent.Id, tool.Id, ct);
            if (assignment is null)
            {
                assignment = ProjectAgentTool.Create(agent.Id, tool.Id);
                assignments.Add(assignment);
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
        }, ToolManagementResult.Saved, _ => ToolManagementResult.Conflict, token);
    }
}
