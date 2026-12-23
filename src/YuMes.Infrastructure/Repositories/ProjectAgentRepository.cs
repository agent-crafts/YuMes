using Microsoft.EntityFrameworkCore;
using YuMes.Domain.Entities;
using YuMes.Domain.Enums;
using YuMes.Domain.Repositories;
using YuMes.Infrastructure.Persistence;

namespace YuMes.Infrastructure.Repositories;

internal sealed class ProjectAgentRepository(YuMesDbContext context) : IProjectAgentRepository
{
    public async Task<IReadOnlyDictionary<Guid, AgentStatus>> ListStatusesAsync(
        Guid projectId,
        CancellationToken token) =>
        await context.ProjectAgents.AsNoTracking().Where(x => x.ProjectId == projectId)
            .ToDictionaryAsync(x => x.AgentId, x => x.Status, token);

    public Task<ProjectAgent?> GetTrackedAsync(Guid projectId, Guid agentId, CancellationToken token) =>
        context.ProjectAgents
            .Include(x => x.Versions)
            .Include(x => x.Tools)
            .AsSplitQuery()
            .SingleOrDefaultAsync(x => x.ProjectId == projectId && x.AgentId == agentId, token);

    public async Task<AgentStatus> GetStatusAsync(Guid projectId, Guid agentId, CancellationToken token) =>
        await context.ProjectAgents.AsNoTracking()
            .Where(x => x.ProjectId == projectId && x.AgentId == agentId)
            .Select(x => (AgentStatus?)x.Status)
            .SingleOrDefaultAsync(token) ?? AgentStatus.Disabled;

    public Task<bool> IsEnabledForUserAsync(
        Guid projectId,
        Guid agentId,
        Guid userId,
        CancellationToken token) =>
        context.ProjectAgents.AnyAsync(x => x.ProjectId == projectId && x.AgentId == agentId
            && x.Status == AgentStatus.Active
            && context.Agents.Any(a => a.Id == agentId)
            && context.Projects.Any(p => p.Id == projectId)
            && context.Users.Any(u => u.Id == userId && u.IsActive
                && (u.Role == UserRole.Owner || context.ProjectMembers.Any(m => m.ProjectId == projectId && m.UserId == userId))), token);

    public async Task<bool> ArchiveActiveVersionAsync(ProjectAgentVersion? previous, CancellationToken token)
    {
        if (previous is null)
        {
            return true;
        }

        var changed = await context.ProjectAgentVersions
            .Where(v => v.Id == previous.Id && v.ProjectAgentId == previous.ProjectAgentId && v.Status == AgentVersionStatus.Active)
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

    public async Task<IReadOnlyDictionary<Guid, IReadOnlyList<Guid>>> ListToolAssignmentsAsync(
        Guid projectId,
        CancellationToken token)
    {
        var assignments = await context.ProjectAgents.AsNoTracking()
            .Where(agent => agent.ProjectId == projectId)
            .SelectMany(agent => agent.Tools.Select(tool => new { agent.AgentId, tool.ToolId }))
            .ToListAsync(token);

        return assignments.GroupBy(assignment => assignment.ToolId)
            .ToDictionary(group => group.Key, group => (IReadOnlyList<Guid>)group.Select(item => item.AgentId).ToArray());
    }

    public async Task RemoveToolAssignmentsAsync(Guid toolId, CancellationToken token)
    {
        await context.ProjectAgentTools
            .Where(assignment => assignment.ToolId == toolId)
            .ExecuteDeleteAsync(token);
    }

    public void Add(ProjectAgent agent) => context.ProjectAgents.Add(agent);
}
