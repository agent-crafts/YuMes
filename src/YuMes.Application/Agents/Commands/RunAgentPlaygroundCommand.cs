using Mediator;
using YuMes.Application.Agents.Enums;
using YuMes.Application.Agents.Playground;
using YuMes.Agentic.Core;
using YuMes.Application.Tools;
using YuMes.Application.ProjectAgents.Helpers;
using YuMes.Domain.Repositories;
using YuMes.Domain.Enums;
using YuMes.Domain.Services;

namespace YuMes.Application.Agents.Commands;

public sealed record RunAgentPlaygroundCommand(
    Guid AgentId,
    string? Prompt,
    IReadOnlyList<AgentConversationTurn> History,
    Guid? ConversationVersion,
    Guid? SelectedVersionId = null,
    bool AllowDraft = false) : ICommand<PlaygroundResult>;

public sealed record PlaygroundResult(
    PlaygroundResultStatus Status,
    string? Output = null,
    Guid? ActiveVersionId = null);

public sealed class RunAgentPlaygroundHandler(
    IAgentRepository agents,
    IAgentRunner runtime,
    AuthorizedToolProvider toolProvider,
    IApplicationContext context,
    IProjectAgentRepository projectAgents,
    IUserRepository users,
    IProjectRepository projects)
    : ICommandHandler<RunAgentPlaygroundCommand, PlaygroundResult>
{
    public async ValueTask<PlaygroundResult> Handle(RunAgentPlaygroundCommand command, CancellationToken token)
    {
        var (id, prompt, history, conversationVersion, selectedVersionId, _) = command;

        if (string.IsNullOrWhiteSpace(prompt) || prompt.Length > PlaygroundHistoryLimits.MaxPromptLength)
        {
            return new(PlaygroundResultStatus.InvalidInput);
        }

        if (history.Count > PlaygroundHistoryLimits.MaxTurns || history.Any(t => t is null
            || string.IsNullOrWhiteSpace(t.User) || t.User.Length > PlaygroundHistoryLimits.MaxUserLength
            || string.IsNullOrWhiteSpace(t.Assistant)
            || t.Assistant.Length > PlaygroundHistoryLimits.MaxAssistantLength)
            || history.Sum(t => (long)t.User.Length + t.Assistant.Length) > PlaygroundHistoryLimits.MaxTotalLength)
        {
            return new(PlaygroundResultStatus.InvalidInput);
        }

        // Published agents keep their history on the server (see RunConversationTurnCommand), so this stateless
        // endpoint never accepts client-supplied history for them. Only draft testing is client-driven.
        if (selectedVersionId is null && (history.Count > 0 || conversationVersion is not null))
        {
            return new(PlaygroundResultStatus.InvalidInput);
        }

        var agent = await agents.GetByIdAsync(id, token);

        if (agent is null)
        {
            return new(PlaygroundResultStatus.NotFound);
        }

        if (context.ProjectId is not Guid projectId || context.UserId is not Guid userId
            || !await projectAgents.IsEnabledForUserAsync(projectId, agent.Id, userId, token))
        {
            return new(PlaygroundResultStatus.Unavailable);
        }

        if (selectedVersionId.HasValue
            && !await ProjectVersionAccess.CanManageAsync(projectId, context, users, projects, token))
        {
            return new(PlaygroundResultStatus.Unavailable);
        }

        var assignment = await projectAgents.GetTrackedAsync(projectId, agent.Id, token);
        var version = selectedVersionId is Guid requestedVersion
            ? assignment?.Versions.SingleOrDefault(v => v.Id == requestedVersion && v.Status == AgentVersionStatus.Draft)
            : assignment?.Versions.SingleOrDefault(v => v.Status == AgentVersionStatus.Active);

        if (version is null || !version.HasConfiguredModel || string.IsNullOrWhiteSpace(version.Instructions))
        {
            return new(PlaygroundResultStatus.Unavailable);
        }

        if (history.Count > 0 && conversationVersion != version.Id)
        {
            return new(PlaygroundResultStatus.VersionChanged);
        }

        var executionContext = await PlaygroundContextBuilder.BuildAsync(userId, projectId, users, projects, token);

        if (executionContext is null)
        {
            return new(PlaygroundResultStatus.Unavailable);
        }

        var instructions = PlaygroundInstructions.Compose(version.Instructions);

        var tools = await toolProvider.ResolveAsync(agent.Id, userId, token);

        var result = await runtime.RunAsync(new AgentRunRequest
        {
            Agent = new AgentDefinition(agent.Name, instructions, version.Model, (float)version.Temperature),
            Input = prompt,
            History = history,
            Context = executionContext,
            Tools = tools
        }, token);

        return new(PlaygroundResultStatus.Completed, result.Output, version.Id);
    }
}
