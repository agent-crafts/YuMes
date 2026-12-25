using YuMes.Agentic.Mcp;
using YuMes.Agentic.Mcp.Transport;

namespace YuMes.Agentic.Tests;

public sealed class McpConnectionOptionsTests
{
    [Theory]
    [InlineData("http://example.com/mcp")]
    [InlineData("https://example.com:8443/mcp")]
    [InlineData("https://localhost/mcp")]
    [InlineData("https://user@example.com/mcp")]
    [InlineData("https://example.com/mcp#fragment")]
    public void RejectsUnsafeEndpoint(string endpoint) =>
        Assert.Throws<ArgumentException>(() => new McpConnectionOptions(new Uri(endpoint)));

    [Theory]
    [InlineData("https://10.0.0.1/mcp")]
    [InlineData("https://100.64.0.1/mcp")]
    [InlineData("https://169.254.169.254/mcp")]
    [InlineData("https://172.16.0.1/mcp")]
    [InlineData("https://192.168.0.1/mcp")]
    [InlineData("https://198.18.0.1/mcp")]
    [InlineData("https://[::ffff:10.0.0.1]/mcp")]
    [InlineData("https://[fc00::1]/mcp")]
    [InlineData("https://[fe80::1]/mcp")]
    [InlineData("https://[2001:db8::1]/mcp")]
    public void RejectsNonPublicAddressBeforeConnection(string endpoint) =>
        Assert.Throws<UnauthorizedAccessException>(
            () => McpHttpHandlerFactory.ValidatePublicAddress(new Uri(endpoint)));

    [Fact]
    public void TransportDisablesImplicitNetworkAndCredentialForwarding()
    {
        using var handler = McpHttpHandlerFactory.Create();

        Assert.False(handler.AllowAutoRedirect);
        Assert.False(handler.UseProxy);
        Assert.False(handler.UseCookies);
        Assert.NotNull(handler.ConnectCallback);
    }

    [Fact]
    public void AnonymousConnectionHasNoCredential()
    {
        var connection = new McpConnectionOptions(new Uri("https://example.com/mcp"));
        Assert.False(connection.RequiresAuthentication);
        Assert.Null(connection.CredentialReference);
    }

    [Fact]
    public void AuthenticatedConnectionPreservesReference()
    {
        var connection = new McpConnectionOptions(new Uri("https://example.com/mcp"), "atlas");
        Assert.True(connection.RequiresAuthentication);
        Assert.Equal("atlas", connection.CredentialReference);
    }

    [Fact]
    public void RejectsBlankCredentialReference() =>
        Assert.Throws<ArgumentException>(() => new McpConnectionOptions(new Uri("https://example.com/mcp"), " "));

    [Fact]
    public void ToolDefinitionPreservesConnectionIdentity()
    {
        var connection = new McpConnectionOptions(new Uri("https://example.com/mcp"), "atlas");
        var tool = new McpToolDefinition("read", "issue_read", "Read issue", connection);

        Assert.Same(connection, tool.Connection);
        Assert.Equal("atlas", tool.Connection.CredentialReference);
    }
}
