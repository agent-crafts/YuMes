using YuMes.Agentic.Mcp;
using YuMes.Application.Tests.Agents;
using YuMes.Application.Tools.Mcp.Commands;
using YuMes.Application.Tools.Mcp.Queries;
using YuMes.Domain.Entities;
using YuMes.Domain.Repositories;

namespace YuMes.Application.Tests.Tools.Mcp;

public sealed class AddMcpServerToolsTests
{
    [Fact]
    public async Task Does_not_import_a_selected_tool_that_was_not_discovered()
    {
        var server = McpServer.Create("Test server", "https://mcp.example.test/mcp");
        var discovery = new RecordingDiscovery(
            [new McpToolMetadata("available_tool", "Available tool.", """{"type":"object"}""")]);
        var unitOfWork = new InlineUnitOfWork();
        var toolAdds = 0;
        var remoteToolAdds = 0;
        var servers = TestProxy<IMcpServerRepository>.Create((method, _) => method.Name switch
        {
            nameof(IMcpServerRepository.GetByIdAsync) => Task.FromResult<McpServer?>(server),
            nameof(IMcpServerRepository.GetEndpointAsync) => Task.FromResult<string?>(server.Endpoint),
            _ => throw new NotSupportedException(method.Name)
        });
        var remoteTools = TestProxy<IMcpToolRepository>.Create((method, _) => method.Name switch
        {
            nameof(IMcpToolRepository.ListByServerIdAsync) =>
                Task.FromResult<IReadOnlyList<McpTool>>([]),
            nameof(IMcpToolRepository.Add) => Increment(ref remoteToolAdds),
            _ => throw new NotSupportedException(method.Name)
        });
        var tools = TestProxy<IToolRepository>.Create((method, _) => method.Name switch
        {
            nameof(IToolRepository.GetByIdAsync) => Task.FromResult<Tool?>(null),
            nameof(IToolRepository.Add) => Increment(ref toolAdds),
            _ => throw new NotSupportedException(method.Name)
        });
        var discoveryHandler = new DiscoverMcpServerToolsHandler(discovery);
        var handler = new AddMcpServerToolsHandler(
            discoveryHandler,
            servers,
            remoteTools,
            tools,
            unitOfWork);

        var added = await handler.Handle(
            new AddMcpServerToolsCommand(server.Id, ["missing_tool"]),
            CancellationToken.None);

        Assert.False(added);
        Assert.Equal(0, toolAdds);
        Assert.Equal(0, remoteToolAdds);
        Assert.Equal(0, unitOfWork.SaveChangesCalls);
    }

    private static object? Increment(ref int count)
    {
        count++;
        return null;
    }

    private sealed class RecordingDiscovery(IReadOnlyList<McpToolMetadata> tools) : IMcpToolDiscovery
    {
        public Task<IReadOnlyList<McpToolMetadata>> DiscoverAsync(
            McpConnectionOptions connection,
            YuMes.Agentic.Mcp.Authentication.IMcpCredentialProvider? credentialProvider = null,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(tools);
    }

    private sealed class InlineUnitOfWork : IUnitOfWork
    {
        public int SaveChangesCalls { get; private set; }

        public Task<int> SaveChangesAsync(CancellationToken token = default)
        {
            SaveChangesCalls++;
            return Task.FromResult(1);
        }

        public async Task<TResult> ExecuteInTransactionAsync<TResult>(
            Func<CancellationToken, Task<TResult>> operation,
            Func<TResult, bool> succeeded,
            Func<PersistenceFailure, TResult> onFailure,
            CancellationToken token = default) =>
            await operation(token);
    }
}
