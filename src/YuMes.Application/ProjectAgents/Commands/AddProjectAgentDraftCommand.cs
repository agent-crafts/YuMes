using Mediator;
using YuMes.Application.ProjectAgents.Helpers;
using YuMes.Application.Projects.Helpers;
using YuMes.Domain.Extensions;
using YuMes.Domain.Repositories;

namespace YuMes.Application.ProjectAgents.Commands;

public sealed record AddProjectAgentDraftCommand(
    Guid ProjectId,
    Guid AgentId,
    string Instructions,
    string Model,
    decimal Temperature,
    bool ExplicitScope = false) : ICommand<AgentSaveResult>;

public sealed class AddProjectAgentDraftHandler(
    IProjectAgentRepository assignments,
    IAgentRepository agents,
    ProjectManagementAccess access,
    IUnitOfWork work)
    : ICommandHandler<AddProjectAgentDraftCommand, AgentSaveResult>
{
    public async ValueTask<AgentSaveResult> Handle(AddProjectAgentDraftCommand command, CancellationToken token)
        => await work.ExecuteAsync(
            async ct =>
            {
                if (!ProjectVersionValidation.IsValid(command.Instructions, command.Model, command.Temperature))
                {
                    return AgentSaveResult.InvalidTransition;
                }

                if (command.ExplicitScope
                    ? await access.GetAsync(command.ProjectId, ct) is null
                    : !await access.CanManageCurrentProjectAsync(command.ProjectId, ct))
                {
                    return AgentSaveResult.NotFound;
                }

                var agent = await agents.GetIdentityByIdAsync(command.AgentId, ct);
                var assignment = await assignments.GetTrackedAsync(command.ProjectId, command.AgentId, ct);

                if (agent is null || assignment is null)
                {
                    return AgentSaveResult.NotFound;
                }

                if (assignment.Versions.Count == 0)
                {
                    return AgentSaveResult.InvalidTransition;
                }

                assignment.AddDraft(command.Instructions, command.Model, command.Temperature);
                return AgentSaveResult.Saved;
            },
            AgentSaveResult.Saved,
            _ => AgentSaveResult.Conflict,
            token);
}
