using Mediator;
using YuMes.Application.Conversations.Enums;
using YuMes.Application.Conversations.Helpers;
using YuMes.Application.Projects.Helpers;
using YuMes.Domain.Entities;
using YuMes.Domain.Enums;
using YuMes.Domain.Extensions;
using YuMes.Domain.Repositories;
using YuMes.Domain.Services;

namespace YuMes.Application.Conversations.Commands;

public sealed record CreateConversationCommand(Guid AgentId, Guid? ExpectedProjectId, bool ExplicitScope = false)
    : ICommand<CreateConversationResult>;

public sealed record CreateConversationResult(
    ConversationStatus Status,
    Guid? ConversationId = null,
    Guid? ProjectAgentVersionId = null);

public sealed class CreateConversationHandler(
    IConversationRepository conversations,
    IProjectAgentRepository projectAgents,
    IUnitOfWork work,
    IApplicationContext context,
    ProjectManagementAccess projectAccess)
    : ICommandHandler<CreateConversationCommand, CreateConversationResult>
{
    public async ValueTask<CreateConversationResult> Handle(CreateConversationCommand command, CancellationToken token)
    {
        if (command.ExpectedProjectId is not Guid expectedProjectId ||
            !(command.ExplicitScope ? await projectAccess.GetAsync(expectedProjectId, token) is not null : await projectAccess.CanManageCurrentProjectAsync(expectedProjectId, token)))
        {
            return new CreateConversationResult(ConversationStatus.ProjectChanged);
        }

        Conversation? created = null;

        var status = await work.ExecuteAsync(
            async ct =>
            {
                var scope = await ConversationAccess.AuthorizeAsync(command.AgentId, context, projectAgents, ct, command.ExplicitScope ? command.ExpectedProjectId : null);

                if (scope is null)
                {
                    return ConversationStatus.NotFound;
                }

                // New conversations always start on the version that is active and configured right now.
                var version = scope.Assignment.Versions.SingleOrDefault(v => v.Status == AgentVersionStatus.Active);

                if (version is null || !version.HasConfiguredModel)
                {
                    return ConversationStatus.Unavailable;
                }

                created = Conversation.Create(scope.UserId, version);
                conversations.Add(created);
                return ConversationStatus.Succeeded;
            },
            ConversationStatus.Succeeded,
            _ => ConversationStatus.Conflict,
            token);

        return status == ConversationStatus.Succeeded && created is not null
            ? new CreateConversationResult(status, created.Id, created.ProjectAgentVersionId)
            : new CreateConversationResult(status);
    }
}
