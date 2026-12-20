using Mediator;
using YuMes.Domain.Enums;
using YuMes.Domain.Repositories;

namespace YuMes.Application.Tools.Native.Queries;

public sealed record DiscoverNativeToolsQuery : IQuery<IReadOnlyList<NativeCatalogEntry>>;

public sealed class DiscoverNativeToolsHandler(NativeToolDefinitions definitions, IToolRepository tools) : IQueryHandler<DiscoverNativeToolsQuery, IReadOnlyList<NativeCatalogEntry>>
{
    public async ValueTask<IReadOnlyList<NativeCatalogEntry>> Handle(DiscoverNativeToolsQuery query, CancellationToken token)
    {
        var available = new List<NativeCatalogEntry>();
        foreach (var definition in definitions.List())
        {
            var existing = await tools.GetNativeByNameIncludingDeletedAsync(definition.Name, token);
            if (existing is null || (existing.Type == ToolType.Native && existing.DeletedAtUtc is not null))
                available.Add(definition);
        }
        return available;
    }
}
