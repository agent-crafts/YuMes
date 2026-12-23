using Mediator;
using YuMes.Application.Agents.Helpers;
using YuMes.Domain.Services;
using YuMes.Domain.Extensions;
using YuMes.Domain.Enums;
using YuMes.Domain.Repositories;

namespace YuMes.Application.Agents.Commands;

public sealed record ActivateAgentVersionCommand(
    Guid AgentId,
    Guid VersionId,
    string? ConfirmationName) : ICommand<AgentSaveResult>;

public sealed class ActivateAgentVersionHandler(
    IAgentRepository agents,
    IUnitOfWork work,
    IUserRepository users,
    IApplicationContext context)
    : ICommandHandler<ActivateAgentVersionCommand, AgentSaveResult>
{
    public async ValueTask<AgentSaveResult> Handle(ActivateAgentVersionCommand command, CancellationToken token)
        => await work.ExecuteAsync(
            async ct =>
            {
                if (!await CatalogAgentAccess.IsOwnerAsync(context, users, ct))
                {
                    return AgentSaveResult.NotFound;
                }

                var agent = await agents.GetByIdAsync(command.AgentId, ct);
                var version = agent?.Versions.SingleOrDefault(v => v.Id == command.VersionId);

                if (agent is null || version is null)
                {
                    return AgentSaveResult.NotFound;
                }

                if (!agent.CanActivate(version))
                {
                    return AgentSaveResult.InvalidTransition;
                }

                if (!string.Equals(agent.Name, command.ConfirmationName, StringComparison.Ordinal))
                {
                    return AgentSaveResult.ConfirmationMismatch;
                }

                var previous = agent.Versions.SingleOrDefault(v => v.Status == AgentVersionStatus.Active);
                agent.Activate(version);
                return await agents.ArchiveActiveVersionAsync(previous, ct)
                    ? AgentSaveResult.Saved
                    : AgentSaveResult.Conflict;
            },
            AgentSaveResult.Saved,
            failure => failure == PersistenceFailure.DuplicateAgentName
                ? AgentSaveResult.DuplicateName
                : AgentSaveResult.Conflict,
            token);
}
