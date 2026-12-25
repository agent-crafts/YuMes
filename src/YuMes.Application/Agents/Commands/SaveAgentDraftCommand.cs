using Mediator;
using YuMes.Application.Agents.Helpers;
using YuMes.Application.ProjectAgents.Commands;
using YuMes.Domain.Repositories;

namespace YuMes.Application.Agents.Commands;

public sealed record SaveAgentDraftCommand(
    Guid AgentId,
    Guid? VersionId,
    string Instructions,
    string Model,
    decimal Temperature,
    bool ProjectVersions,
    Guid? ExpectedProjectId,
    bool ExplicitScope = false) : ICommand<SaveAgentDraftResult>;

public sealed record SaveAgentDraftResult(AgentSaveResult Status, bool ProjectChanged = false);

public sealed class SaveAgentDraftHandler(
    ISender sender,
    AgentVersionScopeAccess scopeAccess)
    : ICommandHandler<SaveAgentDraftCommand, SaveAgentDraftResult>
{
    public async ValueTask<SaveAgentDraftResult> Handle(SaveAgentDraftCommand command, CancellationToken token)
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

        var projectId = scope.Project?.Id;
        var (agentId, versionId, instructions, model, temperature, _, _, _) = command;
        ICommand<AgentSaveResult> save = (projectId, versionId) switch
        {
            (Guid project, Guid version) =>
                new UpdateProjectAgentDraftCommand(project, agentId, version, instructions, model, temperature, command.ExplicitScope),
            (Guid project, null) => new AddProjectAgentDraftCommand(project, agentId, instructions, model, temperature, command.ExplicitScope),
            (null, Guid version) => new UpdateAgentDraftCommand(agentId, version, instructions, model, temperature),
            _ => new AddAgentDraftCommand(agentId, instructions, model, temperature)
        };

        return new(await sender.Send(save, token));
    }
}
