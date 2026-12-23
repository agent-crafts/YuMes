using Mediator;
using YuMes.Application.ProjectAgents.Helpers;
using YuMes.Domain.Services;
using YuMes.Domain.Entities;
using YuMes.Domain.Extensions;
using YuMes.Domain.Enums;
using YuMes.Domain.Repositories;

namespace YuMes.Application.ProjectAgents.Commands;

public sealed record SetProjectAgentStatusCommand(
    Guid ProjectId,
    Guid AgentId,
    AgentStatus Status,
    string? ConfirmationName,
    bool IsOwner) : ICommand<AgentSaveResult>;

public sealed class SetProjectAgentStatusHandler(
    IApplicationContext context,
    IUserRepository users,
    IProjectRepository projects,
    IAgentRepository agents,
    IProjectAgentRepository projectAgents,
    IToolRepository tools,
    IUnitOfWork work)
    : ICommandHandler<SetProjectAgentStatusCommand, AgentSaveResult>
{
    public async ValueTask<AgentSaveResult> Handle(SetProjectAgentStatusCommand command, CancellationToken token)
    {
        if (!Enum.IsDefined(command.Status))
        {
            return AgentSaveResult.InvalidTransition;
        }

        return await work.ExecuteAsync(
            async ct =>
            {
                if (!await ProjectVersionAccess.CanManageAsync(command.ProjectId, context, users, projects, ct))
                {
                    return AgentSaveResult.NotFound;
                }

                var agent = await agents.GetByIdAsync(command.AgentId, ct);

                if (agent is null)
                {
                    return AgentSaveResult.NotFound;
                }

                if (!string.Equals(agent.Name, command.ConfirmationName, StringComparison.Ordinal))
                {
                    return AgentSaveResult.ConfirmationMismatch;
                }

                var assignment = await projectAgents.GetTrackedAsync(command.ProjectId, agent.Id, ct);
                var source = agent.Versions.SingleOrDefault(v => v.Status == AgentVersionStatus.Active);

                if (command.Status == AgentStatus.Active
                    && (assignment is null || assignment.Versions.Count == 0)
                    && source is null)
                {
                    return AgentSaveResult.InvalidTransition;
                }

                if (assignment is null)
                {
                    assignment = ProjectAgent.Create(command.ProjectId, agent.Id);
                    projectAgents.Add(assignment);
                }

                if (command.Status == AgentStatus.Active)
                {
                    if (assignment.Versions.Count == 0)
                    {
                        var defaults = (await tools.ListAsync(ct))
                            .Where(tool => tool.IsActive && tool.IsAllowed(agent.Id))
                            .Select(tool => tool.Id)
                            .Distinct()
                            .ToArray();

                        assignment.InitializeVersion(source!);

                        foreach (var toolId in defaults)
                        {
                            assignment.AssignTool(toolId);
                        }
                    }

                    assignment.Enable();
                }
                else
                {
                    assignment.Disable();
                }

                return AgentSaveResult.Saved;
            },
            AgentSaveResult.Saved,
            _ => AgentSaveResult.Conflict,
            token);
    }
}
