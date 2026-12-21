using Mediator;
using YuMes.Domain.Enums;
using YuMes.Domain.Repositories;

namespace YuMes.Application.Agents.Queries;

public sealed record GetAgentToolsQuery(Guid AgentId) : IQuery<IReadOnlyList<AgentToolSummary>>;

public sealed record AgentToolSummary(Guid Id, string Name, string DisplayName, string Description, ToolType Type);

public sealed class GetAgentToolsHandler(IToolRepository tools)
    : IQueryHandler<GetAgentToolsQuery, IReadOnlyList<AgentToolSummary>>
{
    public async ValueTask<IReadOnlyList<AgentToolSummary>> Handle(GetAgentToolsQuery query, CancellationToken token)
    {
        var assigned = (await tools.ListAsync(token))
            .Where(tool => tool.IsAllowed(query.AgentId))
            .OrderBy(tool => tool.DisplayName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(tool => tool.Id)
            .Select(tool => new AgentToolSummary(tool.Id, tool.Name, tool.DisplayName, tool.Description, tool.Type))
            .ToArray();
        return assigned;
    }
}
