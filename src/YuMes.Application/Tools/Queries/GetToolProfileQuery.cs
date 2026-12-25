using Mediator;
using YuMes.Application.ProjectTools.Queries;
using YuMes.Domain.Entities;
using YuMes.Domain.Enums;
using YuMes.Domain.Repositories;

namespace YuMes.Application.Tools.Queries;

public sealed record GetToolProfileQuery(
    Guid ToolId,
    Guid? ProjectId = null,
    bool IsOwner = false) : IQuery<ToolProfilePage?>;

public sealed record ToolProfileResult(
    ToolSummary Tool,
    IReadOnlyList<AgentSummary> AvailableAgents,
    bool CanManageStatus = false,
    Guid? IntegrationId = null,
    string? IntegrationName = null,
    IReadOnlyDictionary<Guid, int>? ProjectAgentToolCounts = null);

public sealed record ToolProfilePage(Project? Project, ToolProfileResult Profile);

public sealed class GetToolProfileHandler(
    ISender sender,
    IToolRepository tools,
    IAgentRepository agents,
    IMcpToolRepository remoteTools,
    IMcpServerRepository servers,
    IProjectAgentRepository projectAgents)
    : IQueryHandler<GetToolProfileQuery, ToolProfilePage?>
{
    public async ValueTask<ToolProfilePage?> Handle(GetToolProfileQuery query, CancellationToken token)
    {
        var project = await sender.Send(new GetProjectToolScopeQuery(query.ProjectId, query.IsOwner), token);

        if (project is null && (query.ProjectId.HasValue || !query.IsOwner))
        {
            return null;
        }

        var tool = await tools.GetByIdAsync(query.ToolId, token);

        if (tool is null)
        {
            return null;
        }

        Guid? integrationId = null;
        string? integrationName = null;

        if (tool.Type == ToolType.Mcp)
        {
            var remote = await remoteTools.GetByToolIdAsync(tool.Id, token);

            if (remote is not null)
            {
                integrationId = remote.McpServerId;
                integrationName = (await servers.GetByIdAsync(remote.McpServerId, token))?.Name;
            }
        }

        var summary = ToolSummary.From(tool, ToolStatus.Disabled,
            includeSchema: true, includeAssignments: query.IsOwner);
        IReadOnlyList<AgentSummary> profileAgents;

        if (query.IsOwner)
        {
            profileAgents = await agents.ListAsync(token);

        }
        else
        {
            var registered = await projectAgents.ListStatusesAsync(project!.Id, token);
            var assignedIds = tool.Permissions.Select(p => p.AgentId).ToHashSet();
            var scoped = (await agents.ListForProjectAsync(project.Id, token))
                .Where(agent => registered.ContainsKey(agent.Id) && assignedIds.Contains(agent.Id))
                .ToArray();
            profileAgents = scoped
                .Select(agent => new AgentSummary(
                    agent.Id,
                    agent.Name,
                    agent.DisciplineName,
                    agent.Status,
                    agent.ActiveVersionNumber,
                    agent.ActiveModel))
                .ToArray();
            summary = summary with
            {
                AssignedAgentIds = scoped.Select(agent => agent.Id).ToArray(),
                AssignedAgentCount = scoped.Length
            };
        }

        var profile = new ToolProfileResult(
            summary,
            profileAgents,
            false,
            integrationId,
            integrationName);
        return new ToolProfilePage(project, profile);
    }
}
