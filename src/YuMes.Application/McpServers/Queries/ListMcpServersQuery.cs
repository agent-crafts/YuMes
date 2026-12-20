using YuMes.Domain.Entities;
using YuMes.Domain.Repositories;

namespace YuMes.Application.McpServers.Queries;

public sealed class ListMcpServersHandler(IMcpServerRepository servers)
{
    public Task<IReadOnlyList<McpServer>> HandleAsync(CancellationToken token) =>
        servers.ListByStatusAsync(enabled: null, token);
}
