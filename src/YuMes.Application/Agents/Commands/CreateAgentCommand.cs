using Mediator;
using YuMes.Domain.Extensions;
using YuMes.Domain.Entities;
using YuMes.Domain.Enums;
using YuMes.Domain.Repositories;

namespace YuMes.Application.Agents.Commands;

public sealed record CreateAgentCommand(string Name, string? Description, Guid DisciplineId) : ICommand<AgentSaveResult>;

public sealed class CreateAgentHandler(IAgentRepository agents, IDisciplineRepository disciplines, IUnitOfWork work) : ICommandHandler<CreateAgentCommand, AgentSaveResult>
{
    public async ValueTask<AgentSaveResult> Handle(CreateAgentCommand command, CancellationToken token)
        => await work.ExecuteAsync(async ct => { if (command.DisciplineId == Guid.Empty || await disciplines.GetByIdAsync(command.DisciplineId, ct) is not { IsActive: true }) return AgentSaveResult.InvalidDiscipline; agents.Add(Agent.Create(command.Name, command.Description, command.DisciplineId)); return AgentSaveResult.Saved; }, AgentSaveResult.Saved, failure => failure == PersistenceFailure.DuplicateAgentName ? AgentSaveResult.DuplicateName : AgentSaveResult.Conflict, token);
}