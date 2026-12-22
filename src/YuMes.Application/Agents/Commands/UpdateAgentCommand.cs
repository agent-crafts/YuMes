using Mediator;
using YuMes.Domain.Extensions;
using YuMes.Domain.Enums;
using YuMes.Domain.Repositories;

namespace YuMes.Application.Agents.Commands;

public sealed record UpdateAgentCommand(Guid AgentId, string Name, AgentRole Role, string? Description, Guid DepartmentId) : ICommand<AgentSaveResult>;

public sealed class UpdateAgentHandler(IAgentRepository agents, IDepartmentRepository departments, IUnitOfWork work) : ICommandHandler<UpdateAgentCommand, AgentSaveResult>
{
    public async ValueTask<AgentSaveResult> Handle(UpdateAgentCommand command, CancellationToken token) => await work.ExecuteAsync(async ct =>
    {
        var agent = await agents.GetByIdAsync(command.AgentId, ct);
        if (agent is null) return AgentSaveResult.NotFound;
        if (command.DepartmentId == Guid.Empty || await departments.GetByIdAsync(command.DepartmentId, ct) is not { IsActive: true }) return AgentSaveResult.InvalidDepartment;
        agent.Update(command.Name, command.Role, command.Description, command.DepartmentId);
        return AgentSaveResult.Saved;
    }, AgentSaveResult.Saved, failure => failure == PersistenceFailure.DuplicateAgentName ? AgentSaveResult.DuplicateName : AgentSaveResult.Conflict, token);
}