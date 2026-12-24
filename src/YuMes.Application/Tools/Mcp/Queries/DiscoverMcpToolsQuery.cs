using YuMes.Application.McpServers.Helpers;
using Mediator;
using YuMes.Agentic.Mcp.Authentication;
using YuMes.Agentic.Mcp;
using YuMes.Domain.Enums;

namespace YuMes.Application.Tools.Mcp.Queries;

public sealed record DiscoverMcpToolsQuery(
    string Endpoint,
    McpAuthenticationType AuthenticationType,
    string? BearerToken,
    DateTimeOffset? ExpiresAtUtc) : IQuery<IReadOnlyList<McpToolMetadata>>
{
    public McpCredential? Credential { get; init; }

    public override string ToString() => nameof(DiscoverMcpToolsQuery);
}

public sealed class DiscoverMcpToolsHandler(IMcpToolDiscovery discovery)
    : IQueryHandler<DiscoverMcpToolsQuery, IReadOnlyList<McpToolMetadata>>
{
    public async ValueTask<IReadOnlyList<McpToolMetadata>> Handle(
        DiscoverMcpToolsQuery query,
        CancellationToken token)
    {
        var (endpoint, authenticationType, bearerToken, expiresAtUtc) = query;
        if (!Uri.TryCreate(endpoint, UriKind.Absolute, out var uri))
            throw new ArgumentException("An absolute MCP endpoint is required.", nameof(query));

        if (authenticationType == McpAuthenticationType.None &&
            string.IsNullOrEmpty(bearerToken) &&
            expiresAtUtc is null &&
            query.Credential is null)
            return await discovery.DiscoverAsync(new McpConnectionOptions(uri), cancellationToken: token);

        var credential = query.Credential ?? (bearerToken is null ? null : new BearerCredential(bearerToken));
        if (!McpCredentialValidation.IsValid(authenticationType, credential, expiresAtUtc))
            throw new ArgumentException("Invalid authentication settings.");

        var connection = new McpConnectionOptions(uri, "registration");
        var credentialProvider = new RegistrationCredential(connection, credential!);

        return await discovery.DiscoverAsync(
            connection,
            credentialProvider,
            token);
    }

    private sealed class RegistrationCredential(McpConnectionOptions expected, McpCredential credential) : IMcpCredentialProvider
    {
        public Task<McpCredential> GetCredentialAsync(
            McpConnectionOptions connection,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (connection != expected)
                throw new UnauthorizedAccessException("Invalid registration connection.");
            return Task.FromResult(credential);
        }

    }
}
