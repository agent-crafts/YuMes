using YuMes.Domain.Entities;

namespace YuMes.Domain.Repositories;

public interface IMcpServerRepository : IGenericRepository<McpServer>
{
    Task<string?> GetEndpointAsync(Guid id, CancellationToken token);
    Task<IReadOnlyList<McpServer>> ListByStatusAsync(bool? enabled, CancellationToken token);
}
