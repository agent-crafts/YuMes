using Mediator;
using YuMes.Application.ProjectMcpServers.Queries;
using YuMes.Domain.Entities;
using YuMes.Domain.Repositories;
using YuMes.Domain.Services;

namespace YuMes.Application.McpServers.Queries;

public sealed record GetIntegrationCatalogQuery(bool IsOwner, bool? Enabled) : IQuery<IntegrationCatalog>;
public sealed record IntegrationCatalog(IReadOnlyList<McpServer> Servers, Guid? ProjectId,
    IReadOnlyDictionary<Guid, ProjectMcpServerItem> Configurations, IReadOnlyDictionary<Guid, bool> Statuses);

public sealed class GetIntegrationCatalogHandler(IMcpServerRepository servers, IApplicationContext application, ISender sender)
    : IQueryHandler<GetIntegrationCatalogQuery, IntegrationCatalog>
{
    public async ValueTask<IntegrationCatalog> Handle(GetIntegrationCatalogQuery query, CancellationToken token)
    {
        var catalog = await servers.ListByStatusAsync(enabled: null, token);
        var project = application.ProjectId is Guid id
            ? await sender.Send(new ListProjectMcpServersQuery(id, query.IsOwner), token) : null;
        var configurations = (project?.Items ?? []).ToDictionary(item => item.ServerId);
        if (project is not null && query.Enabled.HasValue)
            catalog = catalog.Where(server => (configurations.GetValueOrDefault(server.Id)?.IsEnabled ?? false) == query.Enabled.Value).ToArray();
        return new(catalog, project?.ProjectId, configurations, configurations.ToDictionary(x => x.Key, x => x.Value.IsEnabled));
    }
}
