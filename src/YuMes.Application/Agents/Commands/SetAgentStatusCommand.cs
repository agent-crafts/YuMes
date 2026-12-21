using Mediator;
using YuMes.Domain.Extensions;
using YuMes.Domain.Enums;
using YuMes.Domain.Repositories;

namespace YuMes.Application.Agents.Commands;

public sealed record SetAgentStatusCommand(Guid AgentId, AgentStatus Status, string? ConfirmationName) : ICommand<AgentSaveResult>;

public sealed class SetAgentStatusHandler(IAgentRepository agents, IUnitOfWork work) : ICommandHandler<SetAgentStatusCommand, AgentSaveResult>
{
    public async ValueTask<AgentSaveResult> Handle(SetAgentStatusCommand command, CancellationToken token) => await work.ExecuteAsync(async ct =>
    {
        var agent = await agents.GetByIdAsync(command.AgentId, ct);
        if (agent is null) return AgentSaveResult.NotFound;
        if (!string.Equals(agent.Name, command.ConfirmationName, StringComparison.Ordinal))
            return AgentSaveResult.ConfirmationMismatch;
        agent.Update(agent.Name, agent.Role, agent.Description, command.Status);
        return AgentSaveResult.Saved;
    }, AgentSaveResult.Saved, failure => failure == PersistenceFailure.DuplicateAgentName ? AgentSaveResult.DuplicateName : AgentSaveResult.Conflict, token);
}