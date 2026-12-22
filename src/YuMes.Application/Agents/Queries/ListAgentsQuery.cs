using Mediator;
using YuMes.Domain.Repositories;

namespace YuMes.Application.Agents.Queries;

public sealed record ListAgentsQuery : IQuery<IReadOnlyList<AgentSummary>>;

public sealed class ListAgentsHandler(IAgentRepository agents) : IQueryHandler<ListAgentsQuery, IReadOnlyList<AgentSummary>>
{
    public async ValueTask<IReadOnlyList<AgentSummary>> Handle(ListAgentsQuery query, CancellationToken token)
        => await agents.ListAsync(token);
}
