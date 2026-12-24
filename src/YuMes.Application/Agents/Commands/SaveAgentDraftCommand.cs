using Mediator;
using YuMes.Application.ProjectAgents.Commands;
using YuMes.Application.Projects.Helpers;
using YuMes.Domain.Enums;
using YuMes.Domain.Repositories;
using YuMes.Domain.Services;

namespace YuMes.Application.Agents.Commands;

public sealed record SaveAgentDraftCommand(
    Guid AgentId,
    Guid? VersionId,
    string Instructions,
    string Model,
    decimal Temperature,
    bool ProjectVersions,
    Guid? ExpectedProjectId) : ICommand<SaveAgentDraftResult>;

public sealed record SaveAgentDraftResult(AgentSaveResult Status, bool ProjectChanged = false);

public sealed class SaveAgentDraftHandler(
    ISender sender,
    IApplicationContext context,
    IUserRepository users,
    ProjectManagementAccess access)
    : ICommandHandler<SaveAgentDraftCommand, SaveAgentDraftResult>
{
    public async ValueTask<SaveAgentDraftResult> Handle(SaveAgentDraftCommand command, CancellationToken token)
    {
        if (context.UserId is not Guid userId ||
            await users.GetByIdAsync(userId, token) is not { IsActive: true } user)
        {
            return new(AgentSaveResult.NotFound);
        }

        Guid? projectId = null;
        if (user.Role != UserRole.Owner || command.ProjectVersions)
        {
            if (context.ProjectId is not Guid currentProjectId ||
                await access.GetAsync(currentProjectId, user, token) is null)
            {
                return new(AgentSaveResult.NotFound);
            }

            projectId = currentProjectId;
        }

        if (projectId != command.ExpectedProjectId)
        {
            return new(AgentSaveResult.Conflict, ProjectChanged: true);
        }

        var (agentId, versionId, instructions, model, temperature, _, _) = command;
        ICommand<AgentSaveResult> save = (projectId, versionId) switch
        {
            (Guid project, Guid version) =>
                new UpdateProjectAgentDraftCommand(project, agentId, version, instructions, model, temperature),
            (Guid project, null) => new AddProjectAgentDraftCommand(project, agentId, instructions, model, temperature),
            (null, Guid version) => new UpdateAgentDraftCommand(agentId, version, instructions, model, temperature),
            _ => new AddAgentDraftCommand(agentId, instructions, model, temperature)
        };

        return new(await sender.Send(save, token));
    }
}
