using Mediator;
using YuMes.Application.Agents.Helpers;
using YuMes.Domain.Services;
using YuMes.Domain.Extensions;
using YuMes.Domain.Enums;
using YuMes.Domain.Repositories;

namespace YuMes.Application.Agents.Commands;

public sealed record UpdateAgentCommand(
    Guid AgentId,
    string Name,
    string? Description,
    Guid DisciplineId) : ICommand<AgentSaveResult>;

public sealed class UpdateAgentHandler(
    IAgentRepository agents,
    IDisciplineRepository disciplines,
    IUnitOfWork work,
    IUserRepository users,
    IApplicationContext context)
    : ICommandHandler<UpdateAgentCommand, AgentSaveResult>
{
    public async ValueTask<AgentSaveResult> Handle(UpdateAgentCommand command, CancellationToken token)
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

                if (command.DisciplineId == Guid.Empty
                    || await disciplines.GetByIdAsync(command.DisciplineId, ct) is not { IsActive: true })
                {
                    return AgentSaveResult.InvalidDiscipline;
                }

                agent.Update(command.Name, command.Description, command.DisciplineId);
                return AgentSaveResult.Saved;
            },
            AgentSaveResult.Saved,
            failure => failure == PersistenceFailure.DuplicateAgentName
                ? AgentSaveResult.DuplicateName
                : AgentSaveResult.Conflict,
            token);
}
