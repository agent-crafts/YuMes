using Mediator;
using Microsoft.Extensions.Logging;
using YuMes.Agentic.Mcp;
using YuMes.Application.Tools.Mcp.Queries;

namespace YuMes.Application.McpServers.Queries;

public sealed record DiscoverIntegrationToolsQuery(Guid ServerId, Guid? ProjectId, bool IsOwner)
    : IQuery<IntegrationToolDiscovery?>;
public sealed record IntegrationToolDiscovery(IntegrationProfile Profile, IReadOnlyList<McpToolMetadata>? Tools, string? Error = null);

public sealed class DiscoverIntegrationToolsHandler(ISender sender, ILogger<DiscoverIntegrationToolsHandler> logger)
    : IQueryHandler<DiscoverIntegrationToolsQuery, IntegrationToolDiscovery?>
{
    public async ValueTask<IntegrationToolDiscovery?> Handle(DiscoverIntegrationToolsQuery query, CancellationToken token)
    {
        var profile = await sender.Send(new GetIntegrationProfileQuery(query.ServerId, query.ProjectId, query.IsOwner), token);
        if (profile is null) return null;
        if (!profile.SyncAvailability.CanSync) return new(profile, null, profile.SyncAvailability.Reason);

        try
        {
            var tools = await sender.Send(new DiscoverMcpServerToolsQuery(profile.Server), token);
            return new(profile, tools);
        }
        catch (Exception ex) when (!token.IsCancellationRequested)
        {
            logger.LogWarning("MCP tool discovery failed: {ErrorType}", ex.GetType().Name);
            return new(profile, null, "Discovery failed. Check connectivity and try again.");
        }
    }
}
