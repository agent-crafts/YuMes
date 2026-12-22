using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using YuMes.Domain.Entities;
using YuMes.Domain.Enums;
using YuMes.Domain.Services;
using YuMes.Domain.Repositories;
using YuMes.Infrastructure;
using YuMes.Infrastructure.Persistence;

namespace YuMes.IntegrationTests.Repositories;

public sealed class ProjectMcpServerRepositoryTests
{
    [PostgreSqlFact]
    public async Task Activation_and_settings_are_isolated_per_project()
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:YuMes"] = Environment.GetEnvironmentVariable("YUMES_TEST_POSTGRES")
        }).Build();
        await using var provider = new ServiceCollection().AddInfrastructure(configuration).BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<YuMesDbContext>();
        var repository = scope.ServiceProvider.GetRequiredService<IProjectMcpServerRepository>();
        await using var transaction = await db.Database.BeginTransactionAsync();
        var first = Project.Create($"First {Guid.NewGuid():N}");
        var second = Project.Create($"Second {Guid.NewGuid():N}");
        var server = McpServer.Create("Test integration", "https://example.com/mcp");

        db.AddRange(first, second, server);
        await db.SaveChangesAsync();

        Assert.True(await repository.SetAsync(first.Id, server.Id, true, """{"repository":"org/api"}""", default));
        await db.SaveChangesAsync();
        var other = Assert.IsType<ProjectMcpServerItem>(await repository.GetAsync(second.Id, server.Id, default));
        Assert.False(other.IsEnabled);
        Assert.Equal("{}", other.Settings);
        Assert.True(await repository.SetAsync(second.Id, server.Id, true, """{"repository":"org/web"}""", default));
        await db.SaveChangesAsync();
        Assert.True(await repository.SetAsync(first.Id, server.Id, false, "{}" , default));
        await db.SaveChangesAsync();
        Assert.True((await repository.GetAsync(second.Id, server.Id, default))!.IsEnabled);
        Assert.False((await repository.GetAsync(first.Id, server.Id, default))!.IsEnabled);
        server.SoftDelete();
        await db.SaveChangesAsync();
        Assert.False(await repository.SetAsync(first.Id, server.Id, true, "{}", default));
        await transaction.RollbackAsync();
    }
    [PostgreSqlFact]
    public async Task Mcp_tools_require_project_activation_and_existing_permissions()
    {
        var project = Project.Create($"Project {Guid.NewGuid():N}");
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:YuMes"] = Environment.GetEnvironmentVariable("YUMES_TEST_POSTGRES")
        }).Build();
        var services = new ServiceCollection();
        services.AddScoped<IApplicationContext>(_ => new TestContext(project.Id));
        services.AddInfrastructure(configuration);
        await using var provider = services.BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<YuMesDbContext>();
        var integrations = scope.ServiceProvider.GetRequiredService<IProjectMcpServerRepository>();
        var tools = scope.ServiceProvider.GetRequiredService<IToolRepository>();
        await using var transaction = await db.Database.BeginTransactionAsync();
        var user = User.CreateOwner(Guid.NewGuid().ToString(), $"{Guid.NewGuid():N}@example.com");
        var agent = Agent.Create($"Agent {Guid.NewGuid():N}", AgentRole.ProductManager, null);
        var server = McpServer.Create("Test integration", "https://example.com/mcp");

        var tool = Tool.Create($"test_{Guid.NewGuid():N}", "Test", "Test tool", ToolType.Mcp, """{"type":"object"}""");
        var assignment = ProjectTool.Create(project.Id, tool.Id);
        assignment.Enable();
        tool.GrantPermission(agent.Id);
        tool.SetUserPermissions([UserRole.Owner]);
        var projectAgent = ProjectAgent.Create(project.Id, agent.Id);
        db.AddRange(project, user, agent, server, tool, assignment, projectAgent, McpTool.Create(tool, server, "test"));
        await db.SaveChangesAsync();
        Assert.DoesNotContain(await tools.ListAuthorizedAsync(agent.Id, user.Id), x => x.Id == tool.Id);
        Assert.True(await integrations.SetAsync(project.Id, server.Id, true, "{}", default));
        await db.SaveChangesAsync();
        // An enabled integration and tool do not grant access to a disabled project agent.
        Assert.DoesNotContain(await tools.ListAuthorizedAsync(agent.Id, user.Id), x => x.Id == tool.Id);
        projectAgent.Enable();
        await db.SaveChangesAsync();
        var authorized = Assert.Single(await tools.ListAuthorizedAsync(agent.Id, user.Id), x => x.Id == tool.Id);
        // The invocation check uses a separate connection and cannot see this uncommitted fixture.
        Assert.False(await tools.IsAuthorizedAsync(authorized, agent.Id, user.Id));
        Assert.True(await integrations.SetAsync(project.Id, server.Id, false, "{}", default));
        await db.SaveChangesAsync();
        Assert.DoesNotContain(await tools.ListAuthorizedAsync(agent.Id, user.Id), x => x.Id == tool.Id);
        await transaction.RollbackAsync();
    }

    private sealed record TestContext(Guid? ProjectId) : IApplicationContext
    {
        public Guid? UserId => null;
    }

}
