using Mediator;
using Microsoft.Extensions.Logging;
using YuMes.Agentic.Mcp;
using YuMes.Application.McpServers.Models;
using YuMes.Application.Tools.Mcp.Queries;
using YuMes.Domain.Entities;
using YuMes.Domain.Enums;

namespace YuMes.Application.McpServers.Queries;

public sealed record DiscoverRegistrationToolsQuery(string Name, string Endpoint, McpAuthenticationType AuthenticationType,
    McpCredentialInput Credentials, DateOnly? ExpirationDate) : IQuery<RegistrationDiscoveryResult>
{
    public override string ToString() => nameof(DiscoverRegistrationToolsQuery);
}

public sealed record RegistrationDiscoveryResult(bool Invalid, McpRegistrationConnection? Connection, IReadOnlyList<McpToolMetadata>? Tools);

public sealed class DiscoverRegistrationToolsHandler(ISender sender, ILogger<DiscoverRegistrationToolsHandler> logger)
    : IQueryHandler<DiscoverRegistrationToolsQuery, RegistrationDiscoveryResult>
{
    public async ValueTask<RegistrationDiscoveryResult> Handle(DiscoverRegistrationToolsQuery query, CancellationToken token)
    {
        if (string.IsNullOrWhiteSpace(query.Name) || query.Name.Length > McpServer.NameLimit ||
            string.IsNullOrWhiteSpace(query.Endpoint) || query.Endpoint.Length > McpServer.EndpointLimit)
            return new(true, null, null);

        try
        {
            DateTimeOffset? expiration = query.ExpirationDate is { } date
                ? new DateTimeOffset(date.ToDateTime(TimeOnly.MaxValue), TimeSpan.Zero) : null;
            var connection = new McpRegistrationConnection(query.Name, query.Endpoint, query.AuthenticationType, query.Credentials, expiration);
            var tools = await sender.Send(new DiscoverMcpToolsQuery(query.Endpoint, query.AuthenticationType,
                query.Credentials.BearerToken, expiration) { Credential = query.Credentials.Create(query.AuthenticationType) }, token);
            return new(false, connection, tools);
        }
        catch (Exception ex) when (!token.IsCancellationRequested)
        {
            logger.LogWarning("MCP discovery failed: {ErrorType}", ex.GetType().Name);
            return new(false, null, null);
        }
    }
}
