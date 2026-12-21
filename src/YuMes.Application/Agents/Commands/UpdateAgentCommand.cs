using Mediator;
using YuMes.Domain.Extensions;
using YuMes.Domain.Enums;
using YuMes.Domain.Repositories;

namespace YuMes.Application.Agents.Commands;

public sealed record UpdateAgentCommand(Guid AgentId, string Name, AgentRole Role, string? Description) : ICommand<AgentSaveResult>;

public sealed class UpdateAgentHandler(IAgentRepository agents, IUnitOfWork work) : ICommandHandler<UpdateAgentCommand, AgentSaveResult>
{
    public async ValueTask<AgentSaveResult> Handle(UpdateAgentCommand command, CancellationToken token) => await work.ExecuteAsync(async ct =>
    {
        var agent = await agents.GetByIdAsync(command.AgentId, ct);
        if (agent is null) return AgentSaveResult.NotFound;
        agent.Update(command.Name, command.Role, command.Description, agent.Status);
        return AgentSaveResult.Saved;
    }, AgentSaveResult.Saved, failure => failure == PersistenceFailure.DuplicateAgentName ? AgentSaveResult.DuplicateName : AgentSaveResult.Conflict, token);
}