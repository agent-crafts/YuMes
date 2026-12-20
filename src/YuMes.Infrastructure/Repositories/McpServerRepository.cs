using Microsoft.EntityFrameworkCore;
using YuMes.Domain.Entities;
using YuMes.Domain.Repositories;
using YuMes.Infrastructure.Persistence;

namespace YuMes.Infrastructure.Repositories;

internal sealed class McpServerRepository(YuMesDbContext context) : GenericRepository<McpServer>(context), IMcpServerRepository
{
    public Task<string?> GetEndpointAsync(Guid id, CancellationToken token) =>
        context.Set<McpServer>()
            .Where(server => server.Id == id)
            .Select(server => server.Endpoint)
            .SingleOrDefaultAsync(token);

    public async Task<IReadOnlyList<McpServer>> ListByStatusAsync(bool? enabled, CancellationToken token)
    {
        var query = context.Set<McpServer>().AsNoTracking();
        if (enabled.HasValue) query = query.Where(server => server.IsActive == enabled.Value);
        return await query.OrderBy(server => server.Id).Take(100).ToListAsync(token);
    }
}
