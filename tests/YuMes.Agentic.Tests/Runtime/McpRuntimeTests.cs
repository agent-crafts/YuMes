using System.IO.Pipelines;
using System.Reflection;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using YuMes.Agentic.Core;
using YuMes.Agentic.Mcp;
using YuMes.Agentic.Mcp.Clients;
using YuMes.Agentic.Providers;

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

    [Fact]
    public async Task Runtime_MissingRemoteToolFailsDuringResolutionWithoutExecutingAgent()
    {
        const string endpoint = "https://mcp.example.test/private?credential=do-not-expose";
        const string remoteName = "sensitive_remote_tool";
        var connection = new McpConnectionOptions(new Uri(endpoint));
        var clientToServer = new Pipe();
        var serverToClient = new Pipe();
        var serverTransport = new StreamServerTransport(
            clientToServer.Reader.AsStream(),
            serverToClient.Writer.AsStream(),
            "MCP runtime test");
        await using var server = ModelContextProtocol.Server.McpServer.Create(
            serverTransport,
            new McpServerOptions
            {
                Capabilities = new ServerCapabilities { Tools = new ToolsCapability() },
                ToolCollection = new()
            });
        using var serverCancellation = new CancellationTokenSource();
        var serverTask = server.RunAsync(serverCancellation.Token);
        var mcpClient = await McpClient.CreateAsync(new StreamClientTransport(
            clientToServer.Writer.AsStream(),
            serverToClient.Reader.AsStream()));
        var chatClient = new NeverCalledChatClient();
        var services = new ServiceCollection();
        services.AddSingleton<IChatClientFactory>(new TestChatClientFactory(chatClient));
        services.AddAgenticAI(options => options.UseOpenAI(null, "test-model"));
        services.AddScoped<McpClientScope>(serviceProvider =>
        {
            var runScope = new McpClientScope(serviceProvider.GetRequiredService<McpClientFactory>());
            var clients = (Dictionary<McpConnectionIdentity, McpClient>)typeof(McpClientScope)
                .GetField("_clients", BindingFlags.NonPublic | BindingFlags.Instance)!
                .GetValue(runScope)!;
            clients.Add(McpConnectionIdentity.From(connection), mcpClient);
            return runScope;
        });

        try
        {
            using var provider = services.BuildServiceProvider();
            using var scope = provider.CreateScope();
            var runtime = scope.ServiceProvider.GetRequiredService<IAgentRunner>();
            var tool = new McpToolDefinition(
                "configured_alias",
                remoteName,
                "Read remote data",
                connection)
            {
                Authorize = _ => Task.FromResult(true)
            };

            var error = await Assert.ThrowsAsync<InvalidOperationException>(() => runtime.RunAsync(
                new AgentRunRequest
                {
                    Agent = new AgentDefinition("Atlas", "Read data", "test-model"),
                    Input = "Read data",
                    Tools = [tool]
                }));

            Assert.Equal("ToolResolution", error.Data["YuMes.ExecutionStage"]);
            Assert.Equal("Configured MCP tool was not found.", error.Message);
            Assert.DoesNotContain(endpoint, error.Message);
            Assert.DoesNotContain(remoteName, error.Message);
            Assert.Equal(0, chatClient.ResponseCalls);
        }
        finally
        {
            serverCancellation.Cancel();
            await serverTask;
        }
    }

    private sealed class TestChatClientFactory(IChatClient client) : IChatClientFactory
    {
        public IChatClient Create(string? model = null) => client;
    }

    private sealed class NeverCalledChatClient : IChatClient
    {
        public int ResponseCalls { get; private set; }

        public Task<ChatResponse> GetResponseAsync(
            IEnumerable<ChatMessage> messages,
            ChatOptions? options = null,
            CancellationToken cancellationToken = default)
        {
            ResponseCalls++;
            throw new InvalidOperationException("The agent execution path should not be reached.");
        }

        public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
            IEnumerable<ChatMessage> messages,
            ChatOptions? options = null,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public object? GetService(Type serviceType, object? serviceKey = null) => null;

        public void Dispose()
        {
        }
    }
}
