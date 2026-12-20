using Mediator;
using YuMes.Domain.Entities;
using YuMes.Domain.Enums;
using YuMes.Domain.Repositories;

namespace YuMes.Application.Tools.Queries;

public sealed record ToolSummary(Guid Id, string Name, string DisplayName, string Description, ToolType Type, ToolStatus Status, IReadOnlyList<Guid> AssignedAgentIds, IReadOnlyList<UserRole> AllowedUserRoles, DateTimeOffset CreatedAtUtc = default, DateTimeOffset? UpdatedAtUtc = null, string? InputSchema = null)
{
    internal static ToolSummary From(Tool tool, bool includeSchema = false) => new(tool.Id, tool.Name, tool.DisplayName, tool.Description, tool.Type, tool.Status,
        tool.Permissions.Select(p => p.AgentId).OrderBy(id => id).ToArray(), tool.UserPermissions.Select(p => p.Role).OrderBy(role => role).ToArray(), tool.CreatedAtUtc, tool.UpdatedAtUtc, includeSchema ? tool.InputSchema : null);
}

public sealed record ListToolsQuery(ToolType Type = ToolType.Native, Guid? ServerId = null) : IQuery<ToolCatalogResult>;

public sealed record ToolCatalogResult(
    ToolType Type,
    IReadOnlyList<ToolSummary> Tools,
    IReadOnlyList<McpServer> Servers,
    McpServer? SelectedServer);

public sealed class ListToolsHandler(IToolRepository tools, IMcpServerRepository servers)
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

        return new ToolCatalogResult(query.Type, catalog.Select(tool => ToolSummary.From(tool)).ToArray(),
            availableServers, selectedServer);
    }
}
