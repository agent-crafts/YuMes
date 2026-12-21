using Mediator;
using YuMes.Application.Agents.Enums;
using YuMes.Domain.Entities;
using YuMes.Domain.Enums;
using YuMes.Domain.Repositories;
using YuMes.Domain.Services;

namespace YuMes.Application.Agents.Queries;

public sealed record GetAgentDraftQuery(Guid AgentId, Guid? VersionId, Guid? SourceVersionId,
    bool Redisplay = false) : IQuery<AgentDraftResult>;

public sealed record AgentDraftResult(AgentSelectionStatus Status, AgentDetails? Agent = null,
    AgentVersionDetails? Source = null, string Instructions = "", string Model = "",
    decimal Temperature = AgentVersion.DefaultTemperature);

public sealed class GetAgentDraftHandler(IAgentRepository agents, IConfigService config)
    : IQueryHandler<GetAgentDraftQuery, AgentDraftResult>
{
    public async ValueTask<AgentDraftResult> Handle(GetAgentDraftQuery query, CancellationToken token)
    {
        if (query.VersionId.HasValue && query.SourceVersionId.HasValue)
            return new(AgentSelectionStatus.InvalidSelection);

        var entity = await agents.GetByIdAsync(query.AgentId, token);
        if (entity is null) return new(AgentSelectionStatus.NotFound);

        var agent = AgentDetails.From(entity);
        var selectedId = query.VersionId ?? query.SourceVersionId;
        var version = selectedId.HasValue ? agent.Versions.SingleOrDefault(v => v.Id == selectedId) : null;
        // An invalid submitted form can still be redisplayed if its optional copy source disappeared.
        if (selectedId.HasValue && version is null && (query.VersionId.HasValue || !query.Redisplay))
            return new(AgentSelectionStatus.NotFound);
        if (query.VersionId.HasValue && version?.Status != AgentVersionStatus.Draft)
            return new(AgentSelectionStatus.InvalidTransition);

        return new(AgentSelectionStatus.Found, agent, query.SourceVersionId.HasValue ? version : null,
            version?.Instructions ?? "",
            version is null ? config.DefaultModel ?? "" : version.HasConfiguredModel ? version.Model : "",
            version?.Temperature ?? AgentVersion.DefaultTemperature);
    }
}
