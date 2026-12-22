using YuMes.Domain.Entities;

namespace YuMes.Domain.Repositories;

public interface IMcpToolRepository : IGenericRepository<McpTool>
{
    Task<IReadOnlyList<(McpTool RemoteTool, Tool Detail)>> ListCatalogByServerIdAsync(Guid serverId, CancellationToken token = default);
    Task<McpTool?> GetByToolIdAsync(Guid toolId, CancellationToken token = default);
    Task<IReadOnlyList<McpTool>> ListByServerIdsAsync(IReadOnlyCollection<Guid> serverIds, CancellationToken token = default);
    Task<IReadOnlyList<McpTool>> ListByServerIdAsync(Guid serverId, CancellationToken token = default);
}
