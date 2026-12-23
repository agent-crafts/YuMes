using Mediator;
using YuMes.Application.Agents.Enums;
using YuMes.Application.Agents.Playground;
using YuMes.Agentic.Core;
using YuMes.Agentic.Context;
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

        if (string.IsNullOrWhiteSpace(prompt) || prompt.Length > 12000)
        {
            return new(PlaygroundResultStatus.InvalidInput);
        }

        if (history.Count > 20 || history.Any(t => t is null || string.IsNullOrWhiteSpace(t.User)
            || t.User.Length > 12000 || string.IsNullOrWhiteSpace(t.Assistant) || t.Assistant.Length > 64000)
            || history.Sum(t => (long)t.User.Length + t.Assistant.Length) > 128000)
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

        var user = await users.GetByIdAsync(userId, token);
        var project = await projects.GetByIdAsync(projectId, token);

        if (user is null || !user.IsActive || project is null || !project.IsActive)
        {
            return new(PlaygroundResultStatus.Unavailable);
        }

        var role = UserRole.Owner;

        if (user.Role != UserRole.Owner)
        {
            if (!await projects.IsAssignedAsync(projectId, userId, token))
            {
                return new(PlaygroundResultStatus.Unavailable);
            }

            role = await projects.IsManagerAsync(projectId, userId, token)
                ? UserRole.ProjectManager
                : UserRole.User;
        }

        var items = new List<ContextItem>();

        if (!string.IsNullOrWhiteSpace(user.DisplayName)
            && !user.DisplayName.Contains('@'))
        {
            items.Add(new("user.displayName", user.DisplayName));
        }

        items.Add(new("user.projectRole", role.ToString()));
        items.Add(new("project.name", project.Name));

        if (!string.IsNullOrWhiteSpace(project.Description))
        {
            items.Add(new("project.description", project.Description));
        }

        var instructions = PlaygroundInstructions.Compose(version.Instructions);

        var tools = await toolProvider.ResolveAsync(agent.Id, userId, token);

        var result = await runtime.RunAsync(new AgentRunRequest
        {
            Agent = new AgentDefinition(agent.Name, instructions, version.Model, (float)version.Temperature),
            Input = prompt,
            History = history,
            Context = new AgentContext { Items = items },
            Tools = tools
        }, token);

        return new(PlaygroundResultStatus.Completed, result.Output, version.Id);
    }
}
