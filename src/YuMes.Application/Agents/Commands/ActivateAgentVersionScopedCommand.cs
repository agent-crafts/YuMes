using Mediator;
using YuMes.Application.Agents.Helpers;
using YuMes.Application.ProjectAgents.Commands;
using YuMes.Domain.Repositories;

namespace YuMes.Application.Agents.Commands;

public sealed record ActivateAgentVersionScopedCommand(
    Guid AgentId,
    Guid VersionId,
    string? ConfirmationName,
    bool ProjectVersions,
    Guid? ExpectedProjectId,
    bool ExplicitScope = false) : ICommand<ActivateAgentVersionResult>;

public sealed record ActivateAgentVersionResult(AgentSaveResult Status, bool ProjectChanged = false);

public sealed class ActivateAgentVersionScopedHandler(
    ISender sender,
    AgentVersionScopeAccess scopeAccess)
    : ICommandHandler<ActivateAgentVersionScopedCommand, ActivateAgentVersionResult>
{
    public async ValueTask<ActivateAgentVersionResult> Handle(
        ActivateAgentVersionScopedCommand command,
        CancellationToken token)
    {
        var scope = await scopeAccess.ResolveAsync(command.ProjectVersions, token, command.ExplicitScope ? command.ExpectedProjectId : null);

        if (scope is null)
        {
            return new(AgentSaveResult.NotFound);
        }

        if (!scope.MatchesExpectedProject(command.ExpectedProjectId))
        {
            return new(AgentSaveResult.Conflict, ProjectChanged: true);
        }

        if (scope.Project is not { } project)
        {
            return new(await sender.Send(
                new ActivateAgentVersionCommand(command.AgentId, command.VersionId, command.ConfirmationName),
                token));
        }

        return new(await sender.Send(
            new ActivateProjectAgentVersionCommand(
                project.Id, command.AgentId, command.VersionId, command.ConfirmationName, command.ExplicitScope),
            token));
    }
}
