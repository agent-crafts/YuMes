using Mediator;
using YuMes.Domain.Extensions;
using YuMes.Domain.Enums;
using YuMes.Domain.Repositories;

namespace YuMes.Application.Agents.Commands;

public sealed record UpdateAgentDraftCommand(Guid AgentId, Guid VersionId, string Instructions, string Model, decimal Temperature) : ICommand<AgentSaveResult>;

public sealed class UpdateAgentDraftHandler(IAgentRepository agents, IUnitOfWork work) : ICommandHandler<UpdateAgentDraftCommand, AgentSaveResult>
{
    public async ValueTask<AgentSaveResult> Handle(UpdateAgentDraftCommand command, CancellationToken token) => await work.ExecuteAsync(async ct =>
    {
        var agent = await agents.GetByIdAsync(command.AgentId, ct);
        var version = agent?.Versions.SingleOrDefault(v => v.Id == command.VersionId);
        if (agent is null || version is null) return AgentSaveResult.NotFound;
        if (version.Status != AgentVersionStatus.Draft) return AgentSaveResult.InvalidTransition;
        agent.UpdateDraft(version, command.Instructions, command.Model, command.Temperature);
        return AgentSaveResult.Saved;
    }, AgentSaveResult.Saved, failure => failure == PersistenceFailure.DuplicateAgentName ? AgentSaveResult.DuplicateName : AgentSaveResult.Conflict, token);
}