using Mediator;
using YuMes.Application.ProjectAgents.Helpers;
using YuMes.Domain.Extensions;
using YuMes.Domain.Enums;
using YuMes.Domain.Repositories;
using YuMes.Domain.Services;

namespace YuMes.Application.ProjectAgents.Commands;

public sealed record UpdateProjectAgentDraftCommand(
    Guid ProjectId,
    Guid AgentId,
    Guid VersionId,
    string Instructions,
    string Model,
    decimal Temperature) : ICommand<AgentSaveResult>;

public sealed class UpdateProjectAgentDraftHandler(
    IProjectAgentRepository assignments,
    IAgentRepository agents,
    IUserRepository users,
    IProjectRepository projects,
    IApplicationContext context,
    IUnitOfWork work)
    : ICommandHandler<UpdateProjectAgentDraftCommand, AgentSaveResult>
{
    public async ValueTask<AgentSaveResult> Handle(UpdateProjectAgentDraftCommand command, CancellationToken token)
        => await work.ExecuteAsync(
            async ct =>
            {
                if (!ProjectVersionValidation.IsValid(command.Instructions, command.Model, command.Temperature))
                {
                    return AgentSaveResult.InvalidTransition;
                }

                if (!await ProjectVersionAccess.CanManageAsync(command.ProjectId, context, users, projects, ct))
                {
                    return AgentSaveResult.NotFound;
                }

                var agent = await agents.GetIdentityByIdAsync(command.AgentId, ct);
                var assignment = await assignments.GetTrackedAsync(command.ProjectId, command.AgentId, ct);

                if (agent is null || assignment is null)
                {
                    return AgentSaveResult.NotFound;
                }

                var version = assignment.Versions.SingleOrDefault(v => v.Id == command.VersionId);

                if (version is null)
                {
                    return AgentSaveResult.NotFound;
                }

                if (version.Status != AgentVersionStatus.Draft)
                {
                    return AgentSaveResult.InvalidTransition;
                }

                assignment.UpdateDraft(version, command.Instructions, command.Model, command.Temperature);
                return AgentSaveResult.Saved;
            },
            AgentSaveResult.Saved,
            _ => AgentSaveResult.Conflict,
            token);
}
