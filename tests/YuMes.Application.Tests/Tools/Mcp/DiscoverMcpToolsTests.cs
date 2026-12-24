using YuMes.Agentic.Mcp;
using YuMes.Agentic.Mcp.Authentication;
using YuMes.Application.Tools.Mcp.Queries;
using YuMes.Domain.Enums;

namespace YuMes.Application.Tests.Tools.Mcp;

public sealed class DiscoverMcpToolsTests
{
    [Theory]
    [InlineData("not a URL")]
    [InlineData("http://mcp.example.test/mcp")]
    [InlineData("https://mcp.example.test:8443/mcp")]
    public async Task Rejects_malformed_or_disallowed_endpoints_before_discovery(string endpoint)
    {
        var discovery = new RecordingDiscovery();
        var handler = new DiscoverMcpToolsHandler(discovery);

        await Assert.ThrowsAsync<ArgumentException>(() => handler.Handle(
            new DiscoverMcpToolsQuery(endpoint, McpAuthenticationType.None, null, null),
            CancellationToken.None).AsTask());

        Assert.Equal(0, discovery.Calls);
    }

    [Theory]
    [InlineData(McpAuthenticationType.BearerToken, null, null)]
    [InlineData((McpAuthenticationType)999, "test-token", null)]
    [InlineData(McpAuthenticationType.BearerToken, "test-token", "expired")]
    public async Task Rejects_missing_unsupported_or_expired_credentials_before_discovery(
        McpAuthenticationType authenticationType,
        string? token,
        string? expiration)
    {
        var discovery = new RecordingDiscovery();
        var handler = new DiscoverMcpToolsHandler(discovery);
        var expiresAt = expiration == "expired"
            ? DateTimeOffset.UtcNow.AddMinutes(-1)
            : (DateTimeOffset?)null;

        var error = await Assert.ThrowsAsync<ArgumentException>(() => handler.Handle(
            new DiscoverMcpToolsQuery("https://mcp.example.test/mcp", authenticationType, token, expiresAt),
            CancellationToken.None).AsTask());

        Assert.Equal("Invalid authentication settings.", error.Message);
        Assert.Equal(0, discovery.Calls);
    }

    private sealed class RecordingDiscovery : IMcpToolDiscovery
    {
        public int Calls { get; private set; }

        public Task<IReadOnlyList<McpToolMetadata>> DiscoverAsync(
            McpConnectionOptions connection,
            IMcpCredentialProvider? credentialProvider = null,
            CancellationToken cancellationToken = default)
        {
            Calls++;
            return Task.FromResult<IReadOnlyList<McpToolMetadata>>([]);
        }
    }
}
