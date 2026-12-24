using Microsoft.Extensions.DependencyInjection;
using YuMes.Agentic.Core;
using YuMes.Agentic.Mcp;

namespace YuMes.Agentic.Tests.Runtime;

public sealed class McpRuntimeTests
{
    [Theory]
    [InlineData("https://10.0.0.1/mcp")]
    [InlineData("https://169.254.169.254/mcp")]
    [InlineData("https://[fc00::1]/mcp")]
    [InlineData("https://[::ffff:192.168.1.1]/mcp")]
    public async Task Discovery_PrivateEndpoint_IsDenied(string endpoint)
    {
        var services = new ServiceCollection();
        services.AddAgenticAI(options => options.UseOpenAI(null));
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        var discovery = scope.ServiceProvider.GetRequiredService<IMcpToolDiscovery>();
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            discovery.DiscoverAsync(new McpConnectionOptions(new Uri(endpoint))));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Runtime_MissingOrDeniedAuthorization_RejectsBeforeConnection(bool callback)
    {
        var services = new ServiceCollection();
        services.AddAgenticAI(options => options.UseOpenAI("test-api-key", "test-model"));
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        var runtime = scope.ServiceProvider.GetRequiredService<IAgentRunner>();
        var tool = new McpToolDefinition("remote_tool", "remote", "Read remote data",
            new McpConnectionOptions(new Uri("https://example.invalid/mcp")))
        {
            Authorize = callback ? _ => Task.FromResult(false) : null
        };
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => runtime.RunAsync(
            new AgentRunRequest { Agent = new AgentDefinition("Atlas", "Read data"), Input = "Read", Tools = [tool] }));
    }

    [Fact]
    public async Task Runtime_InvalidRemoteToolMetadata_RejectsBeforeAuthorization()
    {
        var authorizationCalls = 0;
        var services = new ServiceCollection();
        services.AddAgenticAI(options => options.UseOpenAI("test-api-key", "test-model"));
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        var runtime = scope.ServiceProvider.GetRequiredService<IAgentRunner>();
        var tool = new McpToolDefinition(
            "remote_tool",
            null!,
            "Read remote data",
            new McpConnectionOptions(new Uri("https://example.invalid/mcp")))
        {
            Authorize = _ =>
            {
                authorizationCalls++;
                return Task.FromResult(true);
            }
        };

        var error = await Assert.ThrowsAnyAsync<ArgumentException>(() => runtime.RunAsync(
            new AgentRunRequest { Agent = new AgentDefinition("Atlas", "Read data"), Input = "Read", Tools = [tool] }));

        Assert.Equal("ToolResolution", error.Data["YuMes.ExecutionStage"]);
        Assert.Equal(0, authorizationCalls);
    }

    [Fact]
    public async Task Runtime_AuthorizedPrivateEndpoint_IsRejectedByEndpointSecurityPolicy()
    {
        var authorizationCalls = 0;
        var services = new ServiceCollection();
        services.AddAgenticAI(options => options.UseOpenAI("test-api-key", "test-model"));
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        var runtime = scope.ServiceProvider.GetRequiredService<IAgentRunner>();
        var tool = new McpToolDefinition(
            "remote_tool",
            "remote_tool",
            "Read remote data",
            new McpConnectionOptions(new Uri("https://10.0.0.1/mcp")))
        {
            Authorize = _ =>
            {
                authorizationCalls++;
                return Task.FromResult(true);
            }
        };

        var error = await Assert.ThrowsAsync<UnauthorizedAccessException>(() => runtime.RunAsync(
            new AgentRunRequest { Agent = new AgentDefinition("Atlas", "Read data"), Input = "Read", Tools = [tool] }));

        Assert.Equal("ToolResolution", error.Data["YuMes.ExecutionStage"]);
        Assert.Equal(1, authorizationCalls);
    }
}
