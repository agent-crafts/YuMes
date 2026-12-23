using Mediator;
using YuMes.Domain.Entities;
using YuMes.Domain.Enums;
using YuMes.Domain.Repositories;

namespace YuMes.Application.Tools.Queries;

public sealed record ToolSummary(
    Guid Id,
    string Name,
    string DisplayName,
    string Description,
    ToolType Type,
    ToolStatus Status,
    IReadOnlyList<Guid> AssignedAgentIds,
    IReadOnlyList<UserRole> AllowedUserRoles,
    DateTimeOffset CreatedAtUtc = default,
    DateTimeOffset? UpdatedAtUtc = null,
    string? InputSchema = null)
{
    public int AssignedAgentCount { get; init; } = AssignedAgentIds.Count;

    internal static ToolSummary From(
        Tool tool,
        ToolStatus status,
        bool includeSchema = false,
        bool includeAssignments = true) =>
        new(
            tool.Id,
            tool.Name,
            tool.DisplayName,
            tool.Description,
            tool.Type,
            status,
            includeAssignments ? tool.Permissions.Select(p => p.AgentId).OrderBy(id => id).ToArray() : [],
            includeAssignments ? tool.UserPermissions.Select(p => p.Role).OrderBy(role => role).ToArray() : [],
            tool.CreatedAtUtc,
            tool.UpdatedAtUtc,
            includeSchema ? tool.InputSchema : null);
}

public sealed record ListToolsQuery(
    ToolType Type = ToolType.Native,
    Guid? ServerId = null,
    Guid? ProjectId = null,
    bool IncludeAssignments = true) : IQuery<ToolCatalogResult>;

public sealed record ToolCatalogResult(
    ToolType Type,
    IReadOnlyList<ToolSummary> Tools,
    IReadOnlyList<McpServer> Servers,
    McpServer? SelectedServer);

public sealed class ListToolsHandler(
    IToolRepository tools,
    IMcpServerRepository servers,
    IProjectToolRepository projectTools,
    IProjectAgentRepository projectAgents)
    : IQueryHandler<ListToolsQuery, ToolCatalogResult>
{
    public async ValueTask<ToolCatalogResult> Handle(ListToolsQuery query, CancellationToken token)
    {
        var availableServers = query.Type == ToolType.Mcp
            ? (await servers.ListByStatusAsync(enabled: null, token))
                .OrderBy(server => server.Name, StringComparer.OrdinalIgnoreCase)
                .ThenBy(server => server.Id)
                .ToArray()
            : [];
        var selectedServer = availableServers.FirstOrDefault(server => server.Id == query.ServerId)
            ?? availableServers.FirstOrDefault();
        var catalog = await tools.ListFilteredAsync(query.Type, selectedServer?.Id, token);

        var statuses = query.ProjectId is Guid project
            ? await projectTools.ListStatusesAsync(project, token)
            : new Dictionary<Guid, ToolStatus>();
        var projectAgentIds = !query.IncludeAssignments && query.ProjectId is Guid scopedProject
            ? (await projectAgents.ListStatusesAsync(scopedProject, token)).Keys.ToHashSet()
            : new HashSet<Guid>();
        return new ToolCatalogResult(query.Type, catalog.Select(tool =>
        {
            var summary = ToolSummary.From(tool, statuses.GetValueOrDefault(tool.Id, ToolStatus.Disabled),
                includeAssignments: query.IncludeAssignments);
            return query.IncludeAssignments ? summary : summary with
            {
                AssignedAgentCount = tool.Permissions.Select(p => p.AgentId).Distinct().Count(projectAgentIds.Contains)
            };
        }).ToArray(),
            availableServers, selectedServer);
    }
}
