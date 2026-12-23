using Mediator;
using YuMes.Application.ProjectAgents.Helpers;
using YuMes.Domain.Extensions;
using YuMes.Domain.Enums;
using YuMes.Domain.Repositories;
using YuMes.Domain.Services;

namespace YuMes.Application.ProjectAgents.Commands;

public sealed record ActivateProjectAgentVersionCommand(
    Guid ProjectId,
    Guid AgentId,
    Guid VersionId,
    string? ConfirmationName) : ICommand<AgentSaveResult>;

public sealed class ActivateProjectAgentVersionHandler(
    IProjectAgentRepository assignments,
    IAgentRepository agents,
    IUserRepository users,
    IProjectRepository projects,
    IApplicationContext context,
    IUnitOfWork work)
    : ICommandHandler<ActivateProjectAgentVersionCommand, AgentSaveResult>
{
    public async ValueTask<AgentSaveResult> Handle(
        ActivateProjectAgentVersionCommand command,
        CancellationToken token)
        => await work.ExecuteAsync(
            async ct =>
            {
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

                if (version.Status is not (AgentVersionStatus.Draft or AgentVersionStatus.Archived)
                    || !version.HasConfiguredModel)
                {
                    return AgentSaveResult.InvalidTransition;
                }

                if (!string.Equals(agent.Name, command.ConfirmationName, StringComparison.Ordinal))
                {
                    return AgentSaveResult.ConfirmationMismatch;
                }

                var previous = assignment.Versions.SingleOrDefault(v => v.Status == AgentVersionStatus.Active);
                assignment.Activate(version);
                return await assignments.ArchiveActiveVersionAsync(previous, ct)
                    ? AgentSaveResult.Saved
                    : AgentSaveResult.Conflict;
            },
            AgentSaveResult.Saved,
            _ => AgentSaveResult.Conflict,
            token);
}
