using YuMes.Agentic.Mcp.Authentication;
using YuMes.Agentic.Mcp;
using YuMes.Application.Tools.Mcp.Queries;
using YuMes.Domain.Entities;

namespace YuMes.Application.Tests.Tools.Mcp;

public sealed class DiscoverMcpServerToolsTests
{
    [Fact]
    public async Task Anonymous_server_uses_unauthenticated_discovery()
    {
        var server = McpServer.Create("Test server", "https://example.org/mcp");
        var discovery = new RecordingDiscovery();
        var query = new DiscoverMcpServerToolsHandler(discovery);

        await query.Handle(new DiscoverMcpServerToolsQuery(server), CancellationToken.None);

        Assert.Equal(new Uri(server.Endpoint), discovery.AnonymousEndpoint);
        Assert.Null(discovery.AuthenticatedConnection);
    }

    [Fact]
    public async Task Bearer_server_passes_its_id_as_the_credential_reference()
    {
        var server = McpServer.Create("Test server", "https://example.org/mcp", YuMes.Domain.Enums.McpAuthenticationType.BearerToken);
        var discovery = new RecordingDiscovery();
        var credentials = new TestCredentialProvider();
        var query = new DiscoverMcpServerToolsHandler(discovery, credentials);

        await query.Handle(new DiscoverMcpServerToolsQuery(server), CancellationToken.None);

        Assert.Null(discovery.AnonymousEndpoint);
        Assert.Equal(new McpConnectionOptions(new Uri(server.Endpoint), server.Id.ToString("D")),
            discovery.AuthenticatedConnection);
        Assert.Same(credentials, discovery.CredentialProvider);
    }

    private sealed class RecordingDiscovery : IMcpToolDiscovery
    {
        public Uri? AnonymousEndpoint { get; private set; }
        public McpConnectionOptions? AuthenticatedConnection { get; private set; }
        public IMcpCredentialProvider? CredentialProvider { get; private set; }

        public Task<IReadOnlyList<McpToolMetadata>> DiscoverAsync(
            McpConnectionOptions connection,
            IMcpCredentialProvider? credentialProvider = null,
            CancellationToken cancellationToken = default)
        {
            if (connection.RequiresAuthentication)
            {
                AuthenticatedConnection = connection;
                CredentialProvider = credentialProvider;
            }
            else
                AnonymousEndpoint = connection.Endpoint;
            return Task.FromResult<IReadOnlyList<McpToolMetadata>>([]);
        }
    }

    private sealed class TestCredentialProvider : IMcpCredentialProvider
    {
        public Task<McpCredential> GetCredentialAsync(McpConnectionOptions connection, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }
}
