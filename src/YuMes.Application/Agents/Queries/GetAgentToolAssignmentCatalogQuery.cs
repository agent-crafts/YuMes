using Mediator;
using YuMes.Domain.Enums;
using YuMes.Domain.Repositories;

namespace YuMes.Application.Agents.Queries;

public sealed record GetAgentToolAssignmentCatalogQuery(Guid AgentId, Guid? ProjectId) : IQuery<AgentToolAssignmentCatalog>;
public sealed record AgentToolAssignmentOption(AgentToolSummary Tool, Guid? IntegrationId, bool Assigned);
public sealed record AgentToolAssignmentCatalog(IReadOnlyList<AgentToolAssignmentOption> Tools, IReadOnlyList<YuMes.Domain.Entities.McpServer> Integrations);

public sealed class GetAgentToolAssignmentCatalogHandler(IToolRepository tools, IProjectAgentRepository projectAgents, IProjectAgentToolRepository projectAgentTools,
    IMcpToolRepository mcpTools, IMcpServerRepository servers)
    : IQueryHandler<GetAgentToolAssignmentCatalogQuery, AgentToolAssignmentCatalog>
{
    public async ValueTask<AgentToolAssignmentCatalog> Handle(GetAgentToolAssignmentCatalogQuery query, CancellationToken token)
    {
        var assignment = query.ProjectId is Guid projectId
            ? await projectAgents.GetTrackedAsync(projectId, query.AgentId, token) : null;
        var statuses = assignment is not null
            ? await projectAgentTools.ListStatusesAsync(assignment.Id, token) : new Dictionary<Guid, ToolStatus>();
        var integrations = (await servers.ListByStatusAsync(enabled: null, token)).OrderBy(s => s.Name).ToArray();
        var serversById = integrations.ToDictionary(server => server.Id);
        var remotes = await mcpTools.ListByServerIdsAsync(serversById.Keys.ToArray(), token);
        var lookup = remotes.ToDictionary(remote => remote.ToolId, remote => serversById[remote.McpServerId]);
        var options = (await tools.ListAsync(token)).Where(t => t.IsActive && (t.Type == ToolType.Native || lookup.ContainsKey(t.Id)))
            .OrderBy(t => t.DisplayName, StringComparer.OrdinalIgnoreCase).ThenBy(t => t.Id)
            .Select(t => new AgentToolAssignmentOption(new AgentToolSummary(t.Id, t.Name, t.DisplayName, t.Description, t.Type,
                statuses.GetValueOrDefault(t.Id, ToolStatus.Disabled), t.Permissions.Select(p => p.AgentId).Distinct().Count(),
                lookup.GetValueOrDefault(t.Id)?.Name), lookup.GetValueOrDefault(t.Id)?.Id, t.IsAllowed(query.AgentId))).ToArray();
        return new(options, integrations);
    }
}
