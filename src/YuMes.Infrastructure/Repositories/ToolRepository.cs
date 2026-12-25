using Microsoft.EntityFrameworkCore;
using YuMes.Domain.Entities;
using YuMes.Domain.Enums;
using YuMes.Domain.Repositories;
using YuMes.Infrastructure.Persistence;

namespace YuMes.Infrastructure.Repositories;

internal sealed class ToolRepository(YuMesDbContext context, IDbContextFactory<YuMesDbContext> factory) : GenericRepository<Tool>(context), IToolRepository
{
    public async Task<IReadOnlyList<AuthorizedTool>> ListAuthorizedAsync(Guid agentId, Guid userId, CancellationToken token = default)
    {
        if (context.CurrentProjectId is not Guid projectId) return [];
        return await ListAuthorizedForProjectAsync(projectId, agentId, userId, token);
    }

    public async Task<IReadOnlyList<AuthorizedTool>> ListAuthorizedForProjectAsync(Guid projectId, Guid agentId, Guid userId, CancellationToken token = default)
    {
        var allowed = context.Tools.AsNoTracking().Where(t => context.Projects.Any(p => p.Id == projectId && p.IsActive)
            && context.Agents.Any(a => a.Id == agentId)
            && context.ProjectAgents.Any(p => p.ProjectId == projectId && p.AgentId == agentId && p.Status == AgentStatus.Active
                && context.ProjectAgentTools.Any(a => a.ProjectAgentId == p.Id && a.ToolId == t.Id && a.Status == ToolStatus.Active))
            && t.Permissions.Any(p => p.AgentId == agentId)
            && context.Set<User>().Any(u => u.Id == userId && u.IsActive && t.UserPermissions.Any(p => p.Role == u.Role)
                && (u.Role == UserRole.Owner || context.ProjectMembers.Any(m => m.ProjectId == projectId && m.UserId == userId))));
        var native = allowed.Where(t => t.Type == ToolType.Native)
            .Select(t => new { t.Id, t.Name, t.Description, t.Type, Endpoint = (string?)null, RemoteName = (string?)null, ServerId = (Guid?)null, AuthenticationType = McpAuthenticationType.None });
        var mcp = from t in allowed
                  join remote in context.Set<McpTool>() on t.Id equals remote.ToolId
                  join server in context.Set<McpServer>() on remote.McpServerId equals server.Id
                  where t.Type == ToolType.Mcp && server.IsActive && context.ProjectMcpServers.Any(i => i.ProjectId == projectId && i.McpServerId == server.Id && i.IsEnabled)
                  select new { t.Id, t.Name, t.Description, t.Type, Endpoint = (string?)server.Endpoint, RemoteName = (string?)remote.RemoteName, ServerId = (Guid?)server.Id, server.AuthenticationType };
        return await native.Concat(mcp).OrderBy(t => t.Name).ThenBy(t => t.Id)
            .Select(t => new AuthorizedTool(t.Id, t.Name, t.Description, t.Type, t.Endpoint, t.RemoteName, t.ServerId, t.AuthenticationType, projectId))
            .ToListAsync(token);
    }

    public async Task<bool> IsAuthorizedAsync(AuthorizedTool tool, Guid agentId, Guid userId, CancellationToken token = default)
    {
        if (tool.ProjectId is not Guid projectId || context.CurrentProjectId != projectId) return false;
        return await IsAuthorizedForProjectAsync(projectId, tool, agentId, userId, token);
    }

    public async Task<bool> IsAuthorizedForProjectAsync(Guid projectId, AuthorizedTool tool, Guid agentId, Guid userId, CancellationToken token = default)
    {
        if (tool.ProjectId != projectId) return false;
        await using var readContext = await factory.CreateDbContextAsync(token);
        return await readContext.Tools.AnyAsync(t => t.Id == tool.Id && t.Name == tool.Name
            && t.Description == tool.Description && t.Type == tool.Type
            && readContext.Projects.Any(p => p.Id == projectId && p.IsActive)
            && readContext.Agents.Any(a => a.Id == agentId)
            && readContext.ProjectAgents.Any(p => p.ProjectId == projectId && p.AgentId == agentId && p.Status == AgentStatus.Active
                && readContext.ProjectAgentTools.Any(a => a.ProjectAgentId == p.Id && a.ToolId == t.Id && a.Status == ToolStatus.Active))
            && t.Permissions.Any(p => p.AgentId == agentId)
            && readContext.Set<User>().Any(u => u.Id == userId && u.IsActive && t.UserPermissions.Any(p => p.Role == u.Role)
                && (u.Role == UserRole.Owner || readContext.ProjectMembers.Any(m => m.ProjectId == projectId && m.UserId == userId)))
            && (t.Type == ToolType.Native || (t.Type == ToolType.Mcp
                && readContext.Set<McpTool>().Any(m => m.ToolId == t.Id && m.RemoteName == tool.RemoteName
                    && readContext.Set<McpServer>().Any(s => s.Id == m.McpServerId && s.IsActive && s.Endpoint == tool.Endpoint && s.Id == tool.ServerId && s.AuthenticationType == tool.AuthenticationType)
                    && readContext.ProjectMcpServers.Any(i => i.ProjectId == projectId && i.McpServerId == m.McpServerId && i.IsEnabled)))), token);
    }

    public async Task<IReadOnlyList<string>> ListAllowedNamesAsync(Guid agentId, Guid userId, ToolType type, CancellationToken token = default) =>
        (await ListAuthorizedAsync(agentId, userId, token)).Where(t => t.Type == type)
            .Select(t => t.Name).ToArray();

    public async Task<IReadOnlyList<Tool>> ListAsync(CancellationToken token) =>
        await context.Tools.Include(t => t.Permissions).Include(t => t.UserPermissions).AsSplitQuery().AsNoTracking().OrderBy(tool => tool.Name).ThenBy(tool => tool.Id).ToListAsync(token);

    public async Task<IReadOnlyList<Tool>> ListFilteredAsync(ToolType type, Guid? serverId, CancellationToken token)
    {
        if (type == ToolType.Mcp && serverId is null) return [];
        var query = context.Tools.Where(t => t.Type == type);
        if (type == ToolType.Mcp)
            query = query.Where(t => context.Set<McpTool>().Any(m => m.ToolId == t.Id && m.McpServerId == serverId));
        return await query.Include(t => t.Permissions).Include(t => t.UserPermissions)
            .AsSplitQuery().AsNoTracking().OrderBy(t => t.Name).ThenBy(t => t.Id).ToListAsync(token);
    }

    public async Task<IReadOnlyList<Tool>> ListTrackedByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken token = default) =>
        await context.Tools.Where(t => ids.Contains(t.Id)).Include(t => t.Permissions).Include(t => t.UserPermissions)
            .AsSplitQuery().ToListAsync(token);

    public override Task<Tool?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        context.Tools.Include(t => t.Permissions).Include(t => t.UserPermissions).AsSplitQuery().SingleOrDefaultAsync(tool => tool.Id == id, cancellationToken);

    public Task<Tool?> GetNativeByNameIncludingDeletedAsync(string name, CancellationToken token = default) =>
        context.Tools.Include(t => t.Permissions).Include(t => t.UserPermissions).AsSplitQuery().IgnoreQueryFilters().SingleOrDefaultAsync(tool => tool.Type == ToolType.Native && tool.Name == name, token);
}
