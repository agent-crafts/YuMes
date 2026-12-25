using Microsoft.EntityFrameworkCore;
using YuMes.Domain.Entities;
using YuMes.Domain.Enums;
using YuMes.Domain.Repositories;
using YuMes.Infrastructure.Persistence;

namespace YuMes.Infrastructure.Repositories;

internal sealed class AgentRepository(YuMesDbContext context) : GenericRepository<Agent>(context), IAgentRepository
{
    public async Task<IReadOnlyList<ProjectAgentSummary>> ListForProjectAsync(
        Guid projectId,
        CancellationToken token) =>
        await context.Agents
            .AsNoTracking()
            .OrderBy(a => a.Name)
            .ThenBy(a => a.Id)
            .Select(a => new ProjectAgentSummary(
                a.Id,
                a.Name,
                context.Disciplines
                    .Where(d => d.Id == a.DisciplineId)
                    .Select(d => d.Name)
                    .FirstOrDefault() ?? "Unavailable",
                context.ProjectAgents.Where(p => p.ProjectId == projectId && p.AgentId == a.Id)
                    .Select(p => (AgentStatus?)p.Status)
                    .FirstOrDefault() ?? AgentStatus.Disabled,
                context.ProjectAgents
                    .Where(p => p.ProjectId == projectId && p.AgentId == a.Id)
                    .SelectMany(p => p.Versions)
                    .Where(v => v.Status == AgentVersionStatus.Active)
                    .Select(v => (int?)v.VersionNumber)
                    .FirstOrDefault(),
                context.Tools.Count(t => t.Permissions.Any(p => p.AgentId == a.Id)
                    && context.ProjectAgents.Any(p => p.ProjectId == projectId && p.AgentId == a.Id
                        && context.ProjectAgentTools.Any(assignment => assignment.ProjectAgentId == p.Id
                            && assignment.ToolId == t.Id && assignment.Status == ToolStatus.Active))
                    && (t.Type == ToolType.Native || (t.Type == ToolType.Mcp
                        && context.Set<McpTool>().Any(m => m.ToolId == t.Id
                            && context.Set<McpServer>().Any(s => s.Id == m.McpServerId && s.IsActive)
                            && context.ProjectMcpServers.Any(i => i.ProjectId == projectId && i.McpServerId == m.McpServerId && i.IsEnabled))))),
                context.ProjectAgents
                    .Where(p => p.ProjectId == projectId && p.AgentId == a.Id)
                    .SelectMany(p => p.Versions)
                    .Where(v => v.Status == AgentVersionStatus.Active)
                    .Select(v => v.Model)
                    .FirstOrDefault()))
            .ToListAsync(token);

    public async Task<IReadOnlyList<AgentSummary>> ListAsync(CancellationToken token) =>
        await context.Agents
            .AsNoTracking()
            .OrderBy(a => a.Name)
            .ThenBy(a => a.Id)
            .Select(a => new AgentSummary(
                a.Id,
                a.Name,
                context.Disciplines
                    .Where(d => d.Id == a.DisciplineId)
                    .Select(d => d.Name)
                    .FirstOrDefault() ?? "Unavailable",
                context.ProjectAgents
                    .Where(p => p.ProjectId == context.CurrentProjectId && p.AgentId == a.Id)
                    .Select(p => (AgentStatus?)p.Status)
                    .FirstOrDefault() ?? AgentStatus.Disabled,
                a.Versions
                    .Where(v => v.Status == AgentVersionStatus.Active)
                    .Select(v => (int?)v.VersionNumber)
                    .FirstOrDefault(),
                a.Versions
                    .Where(v => v.Status == AgentVersionStatus.Active)
                    .Select(v => v.Model)
                    .FirstOrDefault(), a.Description))
            .ToListAsync(token);

    public async Task<IReadOnlyList<AgentSummary>> SearchAsync(string query, CancellationToken token)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return [];
        }

        var term = query.Trim().ToLowerInvariant();
        return await context.Agents.AsNoTracking()
            .Where(a => a.Name.ToLower().Contains(term) || context.Disciplines.Any(d => d.Id == a.DisciplineId && d.Name.ToLower().Contains(term)))
            .OrderBy(a => a.Name).ThenBy(a => a.Id).Take(30)
            .Select(a => new AgentSummary(
                a.Id,
                a.Name,
                context.Disciplines
                    .Where(d => d.Id == a.DisciplineId)
                    .Select(d => d.Name)
                    .FirstOrDefault() ?? "Unavailable",
                context.ProjectAgents
                    .Where(p => p.ProjectId == context.CurrentProjectId && p.AgentId == a.Id)
                    .Select(p => (AgentStatus?)p.Status)
                    .FirstOrDefault() ?? AgentStatus.Disabled, null, null, a.Description))
            .ToListAsync(token);
    }

    public async Task<bool> ExistAllAsync(IReadOnlyCollection<Guid> ids, CancellationToken token = default)
    {
        var distinctIds = ids.Distinct().ToArray();

        if (distinctIds.Length == 0)
        {
            return true;
        }

        return await context.Agents.CountAsync(a => distinctIds.Contains(a.Id), token) == distinctIds.Length;
    }

    public Task<Agent?> GetIdentityByIdAsync(Guid id, CancellationToken token = default) =>
        context.Agents.SingleOrDefaultAsync(a => a.Id == id, token);

    public Task<AgentVersionSummary?> GetActiveVersionSummaryAsync(
        Guid agentId,
        CancellationToken token = default) =>
        context.AgentVersions.AsNoTracking()
            .Where(version => version.AgentId == agentId && version.Status == AgentVersionStatus.Active)
            .Select(version => new AgentVersionSummary(
                version.VersionNumber,
                version.Instructions,
                version.Model,
                version.Temperature,
                version.ActivatedAtUtc))
            .SingleOrDefaultAsync(token);

    public override Task<Agent?> GetByIdAsync(Guid id, CancellationToken token = default) =>
        context.Agents.Include(a => a.Versions).SingleOrDefaultAsync(a => a.Id == id, token);

    public async Task<bool> ArchiveActiveVersionAsync(AgentVersion? previous, CancellationToken token)
    {
        if (previous is null)
        {
            return true;
        }

        var changed = await context.AgentVersions
            .Where(v => v.Id == previous.Id && v.Status == AgentVersionStatus.Active)
            .ExecuteUpdateAsync(set => set.SetProperty(v => v.Status, AgentVersionStatus.Archived)
                .SetProperty(v => v.UpdatedAtUtc, previous.UpdatedAtUtc)
                .SetProperty(v => v.UpdatedBy, context.CurrentUserId), token);

        if (changed != 1)
        {
            return false;
        }
        await context.Entry(previous).ReloadAsync(token);
        return true;
    }
}
