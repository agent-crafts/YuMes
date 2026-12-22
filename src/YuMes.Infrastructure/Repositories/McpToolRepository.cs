using Microsoft.EntityFrameworkCore;
using YuMes.Domain.Entities;
using YuMes.Domain.Repositories;
using YuMes.Infrastructure.Persistence;

namespace YuMes.Infrastructure.Repositories;

internal sealed class McpToolRepository(YuMesDbContext context) : GenericRepository<McpTool>(context), IMcpToolRepository
{
    public async Task<IReadOnlyList<(McpTool RemoteTool, Tool Detail)>> ListCatalogByServerIdAsync(Guid serverId, CancellationToken token = default)
    {
        var rows = await (from remote in context.McpTools.AsNoTracking()
                          join tool in context.Tools.AsNoTracking().Include(t => t.Permissions) on remote.ToolId equals tool.Id
                          where remote.McpServerId == serverId && tool.Type == YuMes.Domain.Enums.ToolType.Mcp
                          orderby remote.RemoteName, remote.Id
                          select new { RemoteTool = remote, Detail = tool }).ToListAsync(token);
        return rows.Select(row => (row.RemoteTool, row.Detail)).ToArray();
    }

    public Task<McpTool?> GetByToolIdAsync(Guid toolId, CancellationToken token = default) =>
        context.McpTools.SingleOrDefaultAsync(tool => tool.ToolId == toolId, token);

    public async Task<IReadOnlyList<McpTool>> ListByServerIdsAsync(IReadOnlyCollection<Guid> serverIds, CancellationToken token = default) =>
        await context.McpTools.AsNoTracking().Where(tool => serverIds.Contains(tool.McpServerId))
            .OrderBy(tool => tool.RemoteName).ThenBy(tool => tool.Id).ToListAsync(token);

    public async Task<IReadOnlyList<McpTool>> ListByServerIdAsync(Guid serverId, CancellationToken token = default) =>
        await context.McpTools.AsNoTracking().Where(tool => tool.McpServerId == serverId)
            .OrderBy(tool => tool.RemoteName).ThenBy(tool => tool.Id).ToListAsync(token);
}
