using Mediator;
using YuMes.Application.ProjectAgents.Commands;
using YuMes.Application.Projects.Helpers;
using YuMes.Domain.Enums;
using YuMes.Domain.Repositories;
using YuMes.Domain.Services;

namespace YuMes.Application.Agents.Commands;

public sealed record ActivateAgentVersionScopedCommand(
    Guid AgentId,
    Guid VersionId,
    string? ConfirmationName,
    bool ProjectVersions,
    Guid? ExpectedProjectId) : ICommand<ActivateAgentVersionResult>;

public sealed record ActivateAgentVersionResult(AgentSaveResult Status, bool ProjectChanged = false);

public sealed class ActivateAgentVersionScopedHandler(
    ISender sender,
    IApplicationContext context,
    IUserRepository users,
    ProjectManagementAccess access)
    : ICommandHandler<ActivateAgentVersionScopedCommand, ActivateAgentVersionResult>
{
    public async ValueTask<ActivateAgentVersionResult> Handle(
        ActivateAgentVersionScopedCommand command,
        CancellationToken token)
    {
        if (context.UserId is not Guid userId ||
            await users.GetByIdAsync(userId, token) is not { IsActive: true } user)
        {
            return new(AgentSaveResult.NotFound);
        }

        if (user.Role == UserRole.Owner && !command.ProjectVersions)
        {
            if (command.ExpectedProjectId is not null)
            {
                return new(AgentSaveResult.Conflict, ProjectChanged: true);
            }

            return new(await sender.Send(
                new ActivateAgentVersionCommand(command.AgentId, command.VersionId, command.ConfirmationName),
                token));
        }

        if (context.ProjectId is not Guid projectId ||
            await access.GetAsync(projectId, user, token) is null)
        {
            return new(AgentSaveResult.NotFound);
        }

        if (!command.ProjectVersions || command.ExpectedProjectId != projectId)
        {
            return new(AgentSaveResult.Conflict, ProjectChanged: true);
        }

        return new(await sender.Send(
            new ActivateProjectAgentVersionCommand(
                projectId, command.AgentId, command.VersionId, command.ConfirmationName),
            token));
    }
}
