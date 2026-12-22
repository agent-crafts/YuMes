using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using YuMes.Domain.Entities;
using YuMes.Domain.Enums;
using YuMes.Domain.Repositories;
using YuMes.Domain.Services;
using YuMes.Infrastructure;
using YuMes.Infrastructure.Persistence;

namespace YuMes.IntegrationTests.Repositories;

public sealed class ProjectToolRepositoryTests
{
    [PostgreSqlFact]
    public async Task Native_and_mcp_selection_and_invocation_require_same_project_grant()
    {
        var suffix = Guid.NewGuid().ToString("N");
        var first = Project.Create($"First {suffix}");
        var second = Project.Create($"Second {suffix}");
        var user = User.CreateOwner(suffix, $"{suffix}@example.org");
        var agent = Agent.Create($"Agent {suffix}", AgentRole.SoftwareEngineer, null);
        var server = McpServer.Create($"Server {suffix}", $"https://example.org/{suffix}");
        var native = Tool.Create($"native_{suffix}", "Native", "Test native", ToolType.Native);
        var mcp = Tool.Create($"mcp_{suffix}", "MCP", "Test MCP", ToolType.Mcp, """{"type":"object"}""");
        foreach (var tool in new[] { native, mcp })
        {
            tool.GrantPermission(agent.Id);
            tool.SetUserPermissions([UserRole.Owner]);
        }

        var selection = new TestContext { ProjectId = first.Id };
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:YuMes"] = Environment.GetEnvironmentVariable("YUMES_TEST_POSTGRES")
        }).Build();
        var services = new ServiceCollection().AddSingleton<IApplicationContext>(selection).AddInfrastructure(configuration);
        await using var provider = services.BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<YuMesDbContext>();
        var repository = scope.ServiceProvider.GetRequiredService<IToolRepository>();
        var firstNative = ProjectTool.Create(first.Id, native.Id);
        var secondMcp = ProjectTool.Create(second.Id, mcp.Id);
        firstNative.Enable();
        secondMcp.Enable();
        var firstIntegration = ProjectMcpServer.Create(first.Id, server.Id, true, "{}");
        var secondIntegration = ProjectMcpServer.Create(second.Id, server.Id, true, "{}");
        var remote = McpTool.Create(mcp, server, "test");
        var firstAgent = ProjectAgent.Create(first.Id, agent.Id);
        var secondAgent = ProjectAgent.Create(second.Id, agent.Id);
        firstAgent.Enable();
        secondAgent.Enable();
        db.AddRange(first, second, user, agent, native, mcp, server, remote, firstAgent, secondAgent,
            firstNative, secondMcp, firstIntegration, secondIntegration);
        await db.SaveChangesAsync();
        try
        {
            var nativeEntry = Assert.Single(await repository.ListAuthorizedAsync(agent.Id, user.Id));
            Assert.Equal(native.Id, nativeEntry.Id);
            Assert.True(await repository.IsAuthorizedAsync(nativeEntry, agent.Id, user.Id));

            selection.ProjectId = second.Id;
            var mcpEntry = Assert.Single(await repository.ListAuthorizedAsync(agent.Id, user.Id));
            Assert.Equal(mcp.Id, mcpEntry.Id);
            Assert.True(await repository.IsAuthorizedAsync(mcpEntry, agent.Id, user.Id));
            Assert.False(await repository.IsAuthorizedAsync(nativeEntry, agent.Id, user.Id));
            secondMcp.Disable();
            await db.SaveChangesAsync();
            Assert.Empty(await repository.ListAuthorizedAsync(agent.Id, user.Id));
            Assert.False(await repository.IsAuthorizedAsync(mcpEntry, agent.Id, user.Id));
            secondMcp.Enable();
            secondIntegration.Update(false, "{}");
            await db.SaveChangesAsync();
            Assert.Empty(await repository.ListAuthorizedAsync(agent.Id, user.Id));
            Assert.False(await repository.IsAuthorizedAsync(mcpEntry, agent.Id, user.Id));

            selection.ProjectId = first.Id;
            Assert.True(await repository.IsAuthorizedAsync(nativeEntry, agent.Id, user.Id));
            firstAgent.Disable();
            await db.SaveChangesAsync();
            Assert.Empty(await repository.ListAuthorizedAsync(agent.Id, user.Id));
            Assert.False(await repository.IsAuthorizedAsync(nativeEntry, agent.Id, user.Id));
            firstAgent.Enable();
            await db.SaveChangesAsync();
            Assert.True(await repository.IsAuthorizedAsync(nativeEntry, agent.Id, user.Id));
            firstNative.Disable();
            await db.SaveChangesAsync();
            Assert.False(await repository.IsAuthorizedAsync(nativeEntry, agent.Id, user.Id));
            Assert.Empty(await repository.ListAllowedNamesAsync(agent.Id, user.Id, ToolType.Native));
            selection.ProjectId = null;
            Assert.Empty(await repository.ListAuthorizedAsync(agent.Id, user.Id));
        }
        finally
        {
            db.ProjectAgents.RemoveRange(firstAgent, secondAgent);
            db.ProjectTools.RemoveRange(firstNative, secondMcp);
            db.ProjectMcpServers.RemoveRange(firstIntegration, secondIntegration);
            db.McpTools.Remove(remote);
            await db.SaveChangesAsync();
            db.Tools.RemoveRange(native, mcp);
            db.Agents.Remove(agent);
            db.McpServers.Remove(server);
            db.Projects.RemoveRange(first, second);
            db.Users.Remove(user);
            await db.SaveChangesAsync();
        }
    }

    private sealed class TestContext : IApplicationContext
    {
        public Guid? ProjectId { get; set; }
        public Guid? UserId => null;
    }
}
