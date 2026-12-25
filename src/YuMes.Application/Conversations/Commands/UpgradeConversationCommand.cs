using Mediator;
using YuMes.Application.Conversations.Enums;
using YuMes.Application.Conversations.Helpers;
using YuMes.Application.Projects.Helpers;
using YuMes.Domain.Entities;
using YuMes.Domain.Extensions;
using YuMes.Domain.Repositories;
using YuMes.Domain.Services;

namespace YuMes.Application.Conversations.Commands;

/// <summary>
/// Starts a NEW conversation on the agent's latest active version, on behalf of an existing one. The source
/// conversation, its messages and its pinned version are never modified, and no history is copied.
/// </summary>
public sealed record UpgradeConversationCommand(
    Guid AgentId,
    Guid SourceConversationId,
    Guid? ExpectedProjectId, bool ExplicitScope = false)
    : ICommand<UpgradeConversationResult>;

public sealed record UpgradeConversationResult(
    ConversationStatus Status,
    Guid? ConversationId = null,
    Guid? ProjectAgentVersionId = null,
    int? VersionNumber = null,
    string? Model = null);

public sealed class UpgradeConversationHandler(
    IConversationRepository conversations,
    IProjectAgentRepository projectAgents,
    IUnitOfWork work,
    IApplicationContext context,
    ProjectManagementAccess projectAccess)
    : ICommandHandler<UpgradeConversationCommand, UpgradeConversationResult>
{
    public async ValueTask<UpgradeConversationResult> Handle(UpgradeConversationCommand command, CancellationToken token)
    {
        if (command.ExpectedProjectId is not Guid expectedProjectId ||
            !(command.ExplicitScope ? await projectAccess.GetAsync(expectedProjectId, token) is not null : await projectAccess.CanManageCurrentProjectAsync(expectedProjectId, token)))
        {
            return new UpgradeConversationResult(ConversationStatus.ProjectChanged);
        }

        Conversation? created = null;
        ProjectAgentVersion? target = null;

        var status = await work.ExecuteAsync(
            async ct =>
            {
                // Ownership, project membership, agent availability and the source's project-agent association are
                // all re-evaluated now, so access revoked since the page loaded is honored.
                var source = await ConversationAccess.GetConversationAsync(
                    command.AgentId,
                    command.SourceConversationId,
                    context,
                    projectAgents,
                    conversations,
                    ct, command.ExplicitScope ? command.ExpectedProjectId : null);

                if (source is null)
                {
                    return ConversationStatus.NotFound;
                }

                var versions = source.Scope.Assignment.Versions;
                var pinned = versions.Single(v => v.Id == source.Conversation.ProjectAgentVersionId);
                target = versions.SingleOrDefault(v => v.CanUpgradeFrom(pinned));

                if (target is null)
                {
                    return ConversationStatus.UpToDate;
                }

                created = Conversation.Create(source.Scope.UserId, target);
                conversations.Add(created);
                return ConversationStatus.Succeeded;
            },
            ConversationStatus.Succeeded,
            _ => ConversationStatus.Conflict,
            token);

        return status == ConversationStatus.Succeeded && created is not null && target is not null
            ? new UpgradeConversationResult(status, created.Id, target.Id, target.VersionNumber, target.Model)
            : new UpgradeConversationResult(status);
    }
}
