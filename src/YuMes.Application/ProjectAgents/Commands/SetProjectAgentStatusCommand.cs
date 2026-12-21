using Mediator;
using YuMes.Application.ProjectMcpServers.Helpers;
using YuMes.Domain.Entities;
using YuMes.Domain.Extensions;
using YuMes.Domain.Enums;
using YuMes.Domain.Repositories;

namespace YuMes.Application.ProjectAgents.Commands;

public sealed record SetProjectAgentStatusCommand(Guid ProjectId, Guid AgentId, AgentStatus Status, string? ConfirmationName, bool IsOwner) : ICommand<AgentSaveResult>;

public sealed class SetProjectAgentStatusHandler(ProjectMcpAccess access, IAgentRepository agents,
    IProjectAgentRepository projectAgents, IUnitOfWork work) : ICommandHandler<SetProjectAgentStatusCommand, AgentSaveResult>
{
    public async ValueTask<AgentSaveResult> Handle(SetProjectAgentStatusCommand command, CancellationToken token)
    {
        if (!Enum.IsDefined(command.Status)) return AgentSaveResult.InvalidTransition;
        return await work.ExecuteAsync(async ct =>
        {
            if (await access.GetAsync(command.ProjectId, command.IsOwner, ct) is null)
                return AgentSaveResult.NotFound;
            var agent = await agents.GetByIdAsync(command.AgentId, ct);
            if (agent is null) return AgentSaveResult.NotFound;
            if (!string.Equals(agent.Name, command.ConfirmationName, StringComparison.Ordinal))
                return AgentSaveResult.ConfirmationMismatch;
            var assignment = await projectAgents.GetTrackedAsync(command.ProjectId, agent.Id, ct);
            if (assignment is null)
            {
                assignment = ProjectAgent.Create(command.ProjectId, agent.Id);
                projectAgents.Add(assignment);
            }
            if (command.Status == AgentStatus.Active) assignment.Enable();
            else assignment.Disable();
            return AgentSaveResult.Saved;
        }, AgentSaveResult.Saved, _ => AgentSaveResult.Conflict, token);
    }
}
