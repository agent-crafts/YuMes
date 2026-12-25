using Microsoft.EntityFrameworkCore;
using YuMes.Domain.Entities;
using YuMes.Domain.Enums;
using YuMes.Domain.Repositories;
using YuMes.Infrastructure.Persistence;

namespace YuMes.Infrastructure.Repositories;

internal sealed class ProjectMcpServerRepository(YuMesDbContext context, IDbContextFactory<YuMesDbContext> factory) : IProjectMcpServerRepository
{
    private IQueryable<ProjectMcpServerItem> Items(Guid projectId, Guid? serverId = null) =>
        from server in context.McpServers.AsNoTracking().Where(s => !serverId.HasValue || s.Id == serverId.Value).OrderBy(s => s.Name).ThenBy(s => s.Id)
        join config in context.ProjectMcpServers.AsNoTracking().Where(x => x.ProjectId == projectId)
            on server.Id equals config.McpServerId into configs
        from config in configs.DefaultIfEmpty()
        select new ProjectMcpServerItem(server.Id, server.Name, server.Icon,
            config != null && config.IsEnabled, config == null ? "{}" : config.Settings,
            server.AuthenticationType, config != null && config.ProtectedCredential != null,
            config == null ? null : config.ExpiresAtUtc)
        {
            Endpoint = server.Endpoint,
            ToolCount = context.McpTools.Count(m => m.McpServerId == server.Id &&
                context.Tools.Any(t => t.Id == m.ToolId && t.Type == ToolType.Mcp && t.IsActive) &&
                context.ProjectAgents.Any(p => p.ProjectId == projectId && p.Status == AgentStatus.Active &&
                    context.ProjectAgentTools.Any(a => a.ProjectAgentId == p.Id && a.ToolId == m.ToolId && a.Status == ToolStatus.Active)))
        };

    public async Task<IReadOnlyList<ProjectMcpServerItem>> ListAsync(Guid projectId, CancellationToken token) =>
        await Items(projectId).ToListAsync(token);

    public Task<ProjectMcpServerItem?> GetAsync(Guid projectId, Guid serverId, CancellationToken token) =>
        Items(projectId, serverId).SingleOrDefaultAsync(token);

    public Task<ProjectMcpServer?> GetTrackedAsync(Guid projectId, Guid serverId, CancellationToken token) =>
        context.ProjectMcpServers.SingleOrDefaultAsync(x => x.ProjectId == projectId && x.McpServerId == serverId, token);

    public async Task<ProjectMcpServerCredential?> GetCredentialAsync(Guid projectId, Guid serverId, CancellationToken token)
    {
        await using var read = await factory.CreateDbContextAsync(token);
        return await (from config in read.ProjectMcpServers.AsNoTracking()
                      join server in read.McpServers.AsNoTracking() on config.McpServerId equals server.Id
                      where config.ProjectId == projectId && server.Id == serverId
                          && config.IsEnabled && server.IsActive
                          && read.Projects.Any(project => project.Id == projectId && project.IsActive)
                      select new ProjectMcpServerCredential(server.Endpoint, server.AuthenticationType,
                          config.ProtectedCredential, config.ExpiresAtUtc)).SingleOrDefaultAsync(token);
    }

    public async Task ClearCredentialsAsync(Guid serverId, CancellationToken token)
    {
        var configs = await context.ProjectMcpServers.Where(x => x.McpServerId == serverId).ToListAsync(token);
        foreach (var config in configs)
        {
            config.RemoveCredential();
            config.Update(false, config.Settings);
        }
    }

    public async Task<bool> SetAsync(Guid projectId, Guid serverId, bool enabled, string settings, CancellationToken token)
    {
        if (!await context.Projects.AnyAsync(x => x.Id == projectId, token) ||
            !await context.McpServers.AnyAsync(x => x.Id == serverId, token))
            return false;

        var config = await context.ProjectMcpServers.SingleOrDefaultAsync(
            x => x.ProjectId == projectId && x.McpServerId == serverId, token);
        if (config is null) context.ProjectMcpServers.Add(ProjectMcpServer.Create(projectId, serverId, enabled, settings));
        else config.Update(enabled, settings);
        return true;
    }
}
