using Mediator;
using YuMes.Domain.Extensions;
using YuMes.Domain.Entities;
using YuMes.Domain.Enums;
using YuMes.Domain.Repositories;

namespace YuMes.Application.Agents.Commands;

public sealed record CreateAgentCommand(string Name, AgentRole Role, string? Description, Guid DepartmentId) : ICommand<AgentSaveResult>;

public sealed class CreateAgentHandler(IAgentRepository agents, IDepartmentRepository departments, IUnitOfWork work) : ICommandHandler<CreateAgentCommand, AgentSaveResult>
{
    public async ValueTask<AgentSaveResult> Handle(CreateAgentCommand command, CancellationToken token)
        => await work.ExecuteAsync(async ct => { if (command.DepartmentId == Guid.Empty || await departments.GetByIdAsync(command.DepartmentId, ct) is not { IsActive: true }) return AgentSaveResult.InvalidDepartment; agents.Add(Agent.Create(command.Name, command.Role, command.Description, command.DepartmentId)); return AgentSaveResult.Saved; }, AgentSaveResult.Saved, failure => failure == PersistenceFailure.DuplicateAgentName ? AgentSaveResult.DuplicateName : AgentSaveResult.Conflict, token);
}