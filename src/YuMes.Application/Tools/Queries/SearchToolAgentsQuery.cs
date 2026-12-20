using Mediator;
using YuMes.Domain.Repositories;

namespace YuMes.Application.Tools.Queries;

public sealed record SearchToolAgentsQuery(Guid ToolId, string Query) : IQuery<IReadOnlyList<AgentSummary>?>;

public sealed class SearchToolAgentsHandler(IToolRepository tools, IAgentRepository agents)
    : IQueryHandler<SearchToolAgentsQuery, IReadOnlyList<AgentSummary>?>
{
    public async ValueTask<IReadOnlyList<AgentSummary>?> Handle(SearchToolAgentsQuery query, CancellationToken token)
    {
        if (await tools.GetByIdAsync(query.ToolId, token) is null)
            return null;

        return await agents.SearchAsync(query.Query, token);
    }
}
