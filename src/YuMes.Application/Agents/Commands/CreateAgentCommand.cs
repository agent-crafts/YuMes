using Mediator;
using YuMes.Domain.Extensions;
using YuMes.Domain.Entities;
using YuMes.Domain.Enums;
using YuMes.Domain.Repositories;

namespace YuMes.Application.Agents.Commands;

public sealed record CreateAgentCommand(string Name, AgentRole Role, string? Description) : ICommand<AgentSaveResult>;

public sealed class CreateAgentHandler(IAgentRepository agents, IUnitOfWork work) : ICommandHandler<CreateAgentCommand, AgentSaveResult>
{
    public async ValueTask<AgentSaveResult> Handle(CreateAgentCommand command, CancellationToken token)
        => await work.ExecuteAsync(ct => { agents.Add(Agent.Create(command.Name, command.Role, command.Description)); return Task.FromResult(AgentSaveResult.Saved); }, AgentSaveResult.Saved, failure => failure == PersistenceFailure.DuplicateAgentName ? AgentSaveResult.DuplicateName : AgentSaveResult.Conflict, token);
}