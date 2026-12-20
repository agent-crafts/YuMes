using Mediator;
using YuMes.Domain.Entities;
using YuMes.Domain.Repositories;

namespace YuMes.Application.McpServers.Queries;

public sealed record ListMcpServersByStatusQuery(bool? Enabled) : IQuery<IReadOnlyList<McpServer>>;

public sealed class ListMcpServersByStatusHandler(
    IMcpServerRepository servers) : IQueryHandler<ListMcpServersByStatusQuery, IReadOnlyList<McpServer>>
{
    public async ValueTask<IReadOnlyList<McpServer>> Handle(
        ListMcpServersByStatusQuery query,
        CancellationToken cancellationToken) =>
        await servers.ListByStatusAsync(query.Enabled, cancellationToken);
}
