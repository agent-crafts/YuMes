using Mediator;
using YuMes.Application.ProjectAgents.Queries;
using YuMes.Application.Agents.Enums;
using YuMes.Domain.Repositories;

namespace YuMes.Application.Agents.Queries;

public sealed record GetAgentConfirmationQuery(Guid AgentId, Guid? VersionId = null, Guid? ProjectId = null, bool ExplicitScope = false)
    : IQuery<AgentConfirmationResult>;

public sealed record AgentConfirmationResult(
    AgentSelectionStatus Status,
    AgentDetails? Agent = null,
    AgentVersionDetails? Version = null);

public sealed class GetAgentConfirmationHandler(ISender sender)
    : IQueryHandler<GetAgentConfirmationQuery, AgentConfirmationResult>
{
    public async ValueTask<AgentConfirmationResult> Handle(
        GetAgentConfirmationQuery query,
        CancellationToken token)
    {
        var agent = query.ProjectId is Guid projectId
            ? await sender.Send(new GetProjectAgentVersionsQuery(projectId, query.AgentId, query.ExplicitScope), token)
            : await sender.Send(new GetAgentQuery(query.AgentId, CatalogOnly: query.VersionId.HasValue), token);

        if (agent is null)
        {
            return new(AgentSelectionStatus.NotFound);
        }

        if (!query.VersionId.HasValue)
        {
            return new(AgentSelectionStatus.Found, agent);
        }

        var version = agent.Versions.SingleOrDefault(v => v.Id == query.VersionId);

        if (version is null)
        {
            return new(AgentSelectionStatus.NotFound);
        }

        if (!version.CanActivate)
        {
            return new(AgentSelectionStatus.InvalidTransition);
        }

        return new(AgentSelectionStatus.Found, agent, version);
    }
}
