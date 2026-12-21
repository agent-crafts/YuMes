using Mediator;
using YuMes.Domain.Enums;
using YuMes.Domain.Repositories;

namespace YuMes.Application.Agents.Queries;

public sealed record GetAgentToolsQuery(Guid AgentId, Guid? ProjectId = null) : IQuery<IReadOnlyList<AgentToolSummary>>;

public sealed record AgentToolSummary(Guid Id, string Name, string DisplayName, string Description, ToolType Type, ToolStatus Status = ToolStatus.Disabled, int AgentCount = 0, string? IntegrationName = null);

public sealed class GetAgentToolsHandler(IToolRepository tools, IProjectToolRepository projectTools, IMcpToolRepository mcpTools, IMcpServerRepository servers)
    : IQueryHandler<GetAgentToolsQuery, IReadOnlyList<AgentToolSummary>>
{
    public async ValueTask<IReadOnlyList<AgentToolSummary>> Handle(GetAgentToolsQuery query, CancellationToken token)
    {
        var statuses = query.ProjectId is Guid projectId
            ? await projectTools.ListStatusesAsync(projectId, token) : new Dictionary<Guid, ToolStatus>();
        var assigned = (await tools.ListAsync(token))
            .Where(tool => tool.IsAllowed(query.AgentId))
            .OrderBy(tool => tool.DisplayName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(tool => tool.Id)
            .Select(tool => new AgentToolSummary(tool.Id, tool.Name, tool.DisplayName, tool.Description, tool.Type, statuses.GetValueOrDefault(tool.Id, ToolStatus.Disabled), tool.Permissions.Select(p => p.AgentId).Distinct().Count()))
            .ToArray();
        if (!assigned.Any(tool => tool.Type == ToolType.Mcp)) return assigned;
        var integrationNames = new Dictionary<Guid, string>();
        foreach (var server in await servers.ListByStatusAsync(enabled: null, token))
        {
            foreach (var remote in await mcpTools.ListByServerIdAsync(server.Id, token))
                integrationNames[remote.ToolId] = server.Name;
        }
        return assigned.Select(tool => tool with { IntegrationName = integrationNames.GetValueOrDefault(tool.Id) }).ToArray();
    }
}
