using Mediator;
using YuMes.Domain.Repositories;

namespace YuMes.Application.Tools.Queries;

public sealed record GetToolProfileQuery(Guid Id) : IQuery<ToolProfileResult?>;

public sealed record ToolProfileResult(ToolSummary Tool, IReadOnlyList<AgentSummary> AvailableAgents);

public sealed class GetToolProfileHandler(IToolRepository tools, IAgentRepository agents)
    : IQueryHandler<GetToolProfileQuery, ToolProfileResult?>
{
    public async ValueTask<ToolProfileResult?> Handle(GetToolProfileQuery query, CancellationToken token)
    {
        var tool = await tools.GetByIdAsync(query.Id, token);
        if (tool is null)
            return null;

        return new ToolProfileResult(ToolSummary.From(tool, includeSchema: true), await agents.ListAsync(token));
    }
}
