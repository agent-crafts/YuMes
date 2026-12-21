using Mediator;
using YuMes.Application.Agents.Enums;
using YuMes.Domain.Repositories;

namespace YuMes.Application.Agents.Queries;

public sealed record GetAgentConfirmationQuery(Guid AgentId, Guid? VersionId = null)
    : IQuery<AgentConfirmationResult>;

public sealed record AgentConfirmationResult(AgentSelectionStatus Status, AgentDetails? Agent = null,
    AgentVersionDetails? Version = null);

public sealed class GetAgentConfirmationHandler(IAgentRepository agents)
    : IQueryHandler<GetAgentConfirmationQuery, AgentConfirmationResult>
{
    public async ValueTask<AgentConfirmationResult> Handle(GetAgentConfirmationQuery query, CancellationToken token)
    {
        var entity = await agents.GetByIdAsync(query.AgentId, token);
        if (entity is null) return new(AgentSelectionStatus.NotFound);

        var agent = AgentDetails.From(entity);
        if (!query.VersionId.HasValue) return new(AgentSelectionStatus.Found, agent);

        var version = agent.Versions.SingleOrDefault(v => v.Id == query.VersionId);
        if (version is null) return new(AgentSelectionStatus.NotFound);
        if (!version.CanActivate) return new(AgentSelectionStatus.InvalidTransition);

        return new(AgentSelectionStatus.Found, agent, version);
    }
}
