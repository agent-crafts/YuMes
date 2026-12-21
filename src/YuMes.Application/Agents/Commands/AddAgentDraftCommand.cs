using Mediator;
using YuMes.Domain.Extensions;
using YuMes.Domain.Repositories;

namespace YuMes.Application.Agents.Commands;

public sealed record AddAgentDraftCommand(Guid AgentId, string Instructions, string Model, decimal Temperature) : ICommand<AgentSaveResult>;

public sealed class AddAgentDraftHandler(IAgentRepository agents, IUnitOfWork work) : ICommandHandler<AddAgentDraftCommand, AgentSaveResult>
{
    public async ValueTask<AgentSaveResult> Handle(AddAgentDraftCommand command, CancellationToken token) => await work.ExecuteAsync(async ct =>
    {
        var agent = await agents.GetByIdAsync(command.AgentId, ct);
        if (agent is null) return AgentSaveResult.NotFound;
        agent.AddDraft(command.Instructions, command.Model, command.Temperature);
        return AgentSaveResult.Saved;
    }, AgentSaveResult.Saved, failure => failure == PersistenceFailure.DuplicateAgentName ? AgentSaveResult.DuplicateName : AgentSaveResult.Conflict, token);
}