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
        var allowed = context.Tools.AsNoTracking().Where(t => t.Status == ToolStatus.Active
            && t.Permissions.Any(p => p.AgentId == agentId)
            && context.Set<User>().Any(u => u.Id == userId && u.IsActive && t.UserPermissions.Any(p => p.Role == u.Role)));
        var native = allowed.Where(t => t.Type == ToolType.Native)
            .Select(t => new { t.Id, t.Name, t.Description, t.Type, Endpoint = (string?)null, RemoteName = (string?)null, ServerId = (Guid?)null, AuthenticationType = McpAuthenticationType.None });
        var mcp = from t in allowed
                  join remote in context.Set<McpTool>() on t.Id equals remote.ToolId
                  join server in context.Set<McpServer>() on remote.McpServerId equals server.Id
                  where t.Type == ToolType.Mcp && server.IsEnabled && context.CurrentProjectId != null
                    && context.ProjectIntegrations.Any(i => i.ProjectId == context.CurrentProjectId && i.McpServerId == server.Id && i.IsEnabled)
                  select new { t.Id, t.Name, t.Description, t.Type, Endpoint = (string?)server.Endpoint, RemoteName = (string?)remote.RemoteName, ServerId = (Guid?)server.Id, server.AuthenticationType };
        return await native.Concat(mcp).OrderBy(t => t.Name).ThenBy(t => t.Id)
            .Select(t => new AuthorizedTool(t.Id, t.Name, t.Description, t.Type, t.Endpoint, t.RemoteName, t.ServerId, t.AuthenticationType))
            .ToListAsync(token);
    }

    public async Task<bool> IsAuthorizedAsync(AuthorizedTool tool, Guid agentId, Guid userId, CancellationToken token = default)
    {
        await using var readContext = await factory.CreateDbContextAsync(token);
        return await readContext.Tools.AnyAsync(t => t.Id == tool.Id && t.Name == tool.Name
            && t.Description == tool.Description && t.Type == tool.Type && t.Status == ToolStatus.Active
            && t.Permissions.Any(p => p.AgentId == agentId)
            && readContext.Set<User>().Any(u => u.Id == userId && u.IsActive && t.UserPermissions.Any(p => p.Role == u.Role))
            && (t.Type == ToolType.Native || (t.Type == ToolType.Mcp
                && readContext.Set<McpTool>().Any(m => m.ToolId == t.Id && m.RemoteName == tool.RemoteName
                    && readContext.Set<McpServer>().Any(s => s.Id == m.McpServerId && s.IsEnabled && s.Endpoint == tool.Endpoint && s.Id == tool.ServerId && s.AuthenticationType == tool.AuthenticationType)
                    && context.CurrentProjectId != null && readContext.ProjectIntegrations.Any(i => i.ProjectId == context.CurrentProjectId && i.McpServerId == m.McpServerId && i.IsEnabled)))), token);
    }

    public async Task<IReadOnlyList<string>> ListAllowedNamesAsync(Guid agentId, Guid userId, ToolType type, CancellationToken token = default) =>
        await context.Tools
            .Where(t => t.Type == type && t.Status == ToolStatus.Active && t.Permissions.Any(p => p.AgentId == agentId)
                && context.Set<User>().Any(u => u.Id == userId && u.IsActive && t.UserPermissions.Any(p => p.Role == u.Role)))
            .Select(t => t.Name)
            .ToListAsync(token);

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

    public override Task<Tool?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        context.Tools.Include(t => t.Permissions).Include(t => t.UserPermissions).AsSplitQuery().SingleOrDefaultAsync(tool => tool.Id == id, cancellationToken);

    public Task<Tool?> GetNativeByNameIncludingDeletedAsync(string name, CancellationToken token = default) =>
        context.Tools.Include(t => t.Permissions).Include(t => t.UserPermissions).AsSplitQuery().IgnoreQueryFilters().SingleOrDefaultAsync(tool => tool.Type == ToolType.Native && tool.Name == name, token);
}
