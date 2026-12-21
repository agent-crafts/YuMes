using Mediator;
using YuMes.Domain.Repositories;
using YuMes.Domain.Enums;

namespace YuMes.Application.Tools.Queries;

public sealed record GetToolProfileQuery(Guid Id, Guid? ProjectId = null, bool IncludeAssignments = true) : IQuery<ToolProfileResult?>;

public sealed record ToolProfileResult(ToolSummary Tool, IReadOnlyList<AgentSummary> AvailableAgents, bool CanManageStatus = false, Guid? IntegrationId = null, string? IntegrationName = null);

public sealed class GetToolProfileHandler(IToolRepository tools, IAgentRepository agents, IProjectToolRepository projectTools,
    IMcpToolRepository remoteTools, IProjectMcpServerRepository integrations, IMcpServerRepository servers)
    : IQueryHandler<GetToolProfileQuery, ToolProfileResult?>
{
    public async ValueTask<ToolProfileResult?> Handle(GetToolProfileQuery query, CancellationToken token)
    {
        var tool = await tools.GetByIdAsync(query.Id, token);
        if (tool is null)
            return null;

        var statuses = query.ProjectId is Guid project
            ? await projectTools.ListStatusesAsync(project, token) : new Dictionary<Guid, ToolStatus>();
        var canManageStatus = query.ProjectId.HasValue;
        Guid? integrationId = null;
        string? integrationName = null;
        if (tool.Type == ToolType.Mcp)
        {
            var remote = await remoteTools.GetByToolIdAsync(tool.Id, token);
            if (remote is not null)
            {
                integrationId = remote.McpServerId;
                integrationName = (await servers.GetByIdAsync(remote.McpServerId, token))?.Name;
                if (canManageStatus)
                    canManageStatus = (await integrations.GetAsync(query.ProjectId!.Value, remote.McpServerId, token))?.IsEnabled == true;
            }
            else
            {
                canManageStatus = false;
            }
        }
        return new ToolProfileResult(ToolSummary.From(tool,
            statuses.GetValueOrDefault(tool.Id, ToolStatus.Disabled), includeSchema: true,
            includeAssignments: query.IncludeAssignments), query.IncludeAssignments ? await agents.ListAsync(token) : [], canManageStatus,
            integrationId, integrationName);
    }
}
