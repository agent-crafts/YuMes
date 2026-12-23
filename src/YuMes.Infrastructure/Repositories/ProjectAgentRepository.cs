using Microsoft.EntityFrameworkCore;
using YuMes.Domain.Entities;
using YuMes.Domain.Enums;
using YuMes.Domain.Repositories;
using YuMes.Infrastructure.Persistence;

namespace YuMes.Infrastructure.Repositories;

internal sealed class ProjectAgentRepository(YuMesDbContext context) : IProjectAgentRepository
{
    public async Task<IReadOnlyDictionary<Guid, AgentStatus>> ListStatusesAsync(Guid projectId, CancellationToken token) =>
        await context.ProjectAgents.AsNoTracking().Where(x => x.ProjectId == projectId)
            .ToDictionaryAsync(x => x.AgentId, x => x.Status, token);

    public Task<ProjectAgent?> GetTrackedAsync(Guid projectId, Guid agentId, CancellationToken token) =>
        context.ProjectAgents.Include(x => x.Versions).SingleOrDefaultAsync(x => x.ProjectId == projectId && x.AgentId == agentId, token);

    public async Task<AgentStatus> GetStatusAsync(Guid projectId, Guid agentId, CancellationToken token) =>
        await context.ProjectAgents.AsNoTracking()
            .Where(x => x.ProjectId == projectId && x.AgentId == agentId)
            .Select(x => (AgentStatus?)x.Status).SingleOrDefaultAsync(token) ?? AgentStatus.Disabled;

    public Task<bool> IsEnabledForUserAsync(Guid projectId, Guid agentId, Guid userId, CancellationToken token) =>
        context.ProjectAgents.AnyAsync(x => x.ProjectId == projectId && x.AgentId == agentId
            && x.Status == AgentStatus.Active
            && context.Agents.Any(a => a.Id == agentId)
            && context.Projects.Any(p => p.Id == projectId)
            && context.Users.Any(u => u.Id == userId && u.IsActive
                && (u.Role == UserRole.Owner || context.ProjectMembers.Any(m => m.ProjectId == projectId && m.UserId == userId))), token);

    public void Add(ProjectAgent agent) => context.ProjectAgents.Add(agent);
}
