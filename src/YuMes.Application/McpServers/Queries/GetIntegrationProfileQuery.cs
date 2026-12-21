using Mediator;
using YuMes.Application.McpServers.Models;
using YuMes.Application.ProjectMcpServers.Queries;
using YuMes.Application.ProjectTools.Queries;
using YuMes.Application.Tools.Mcp.Queries;
using YuMes.Domain.Entities;
using YuMes.Domain.Enums;
using YuMes.Domain.Repositories;
using YuMes.Domain.Services;

namespace YuMes.Application.McpServers.Queries;

public sealed record GetIntegrationProfileQuery(Guid ServerId, Guid? ProjectId, bool IsOwner)
    : IQuery<IntegrationProfile?>;

public sealed record IntegrationProfile(McpServer Server, Project? Project, ProjectMcpServerItem? Integration,
    IReadOnlyList<McpTool>? RemoteTools, IReadOnlyList<Tool>? ToolDetails,
    IReadOnlyDictionary<Guid, ToolStatus>? ProjectToolStatuses, McpToolSyncAvailability SyncAvailability);

public sealed class GetIntegrationProfileHandler(ISender sender, IApplicationContext application)
    : IQueryHandler<GetIntegrationProfileQuery, IntegrationProfile?>
{
    public async ValueTask<IntegrationProfile?> Handle(GetIntegrationProfileQuery query, CancellationToken token)
    {
        var server = await sender.Send(new GetMcpServerQuery(query.ServerId), token);
        if (server is null) return null;
        var project = await sender.Send(new GetProjectToolScopeQuery(query.ProjectId, query.IsOwner), token);
        if (project is null && query.ProjectId.HasValue && !query.IsOwner) return null;
        var integration = project is null ? null
            : await sender.Send(new GetProjectMcpServerQuery(project.Id, server.Id, query.IsOwner), token);
        var sync = McpToolSyncAvailability.Evaluate(server, project?.Id, application.ProjectId, integration, query.IsOwner);
        if (!query.IsOwner && project is null) return new(server, null, null, null, null, null, sync);
        var catalog = await sender.Send(new ListMcpServerToolsQuery(server.Id), token);
        var statuses = project is null ? new Dictionary<Guid, ToolStatus>()
            : await sender.Send(new ListProjectToolStatusesQuery(project.Id, query.IsOwner), token);
        return new(server, project, integration, catalog.Select(row => row.RemoteTool).ToArray(),
            catalog.Select(row => row.Detail).ToArray(), statuses, sync);
    }
}
