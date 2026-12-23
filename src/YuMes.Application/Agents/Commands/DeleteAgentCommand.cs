using Mediator;
using YuMes.Application.Agents.Helpers;
using YuMes.Domain.Services;
using YuMes.Domain.Extensions;
using YuMes.Domain.Repositories;

namespace YuMes.Application.Agents.Commands;

public sealed record DeleteAgentCommand(Guid AgentId, string? ConfirmationName) : ICommand<AgentSaveResult>;

public sealed class DeleteAgentHandler(
    IAgentRepository agents,
    IUnitOfWork work,
    IUserRepository users,
    IApplicationContext context)
    : ICommandHandler<DeleteAgentCommand, AgentSaveResult>
{
    public async ValueTask<AgentSaveResult> Handle(DeleteAgentCommand command, CancellationToken token)
        => await work.ExecuteAsync(
            async ct =>
            {
                if (!await CatalogAgentAccess.IsOwnerAsync(context, users, ct))
                {
                    return AgentSaveResult.NotFound;
                }

                var agent = await agents.GetByIdAsync(command.AgentId, ct);

                if (agent is null)
                {
                    return AgentSaveResult.NotFound;
                }

                if (!string.Equals(agent.Name, command.ConfirmationName, StringComparison.Ordinal))
                {
                    return AgentSaveResult.ConfirmationMismatch;
                }

                agent.SoftDelete();
                return AgentSaveResult.Saved;
            },
            AgentSaveResult.Saved,
            failure => failure == PersistenceFailure.DuplicateAgentName
                ? AgentSaveResult.DuplicateName
                : AgentSaveResult.Conflict,
            token);
}
