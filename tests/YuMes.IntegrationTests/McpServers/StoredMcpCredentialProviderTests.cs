using Microsoft.EntityFrameworkCore;
using YuMes.Agentic.Mcp.Authentication;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using YuMes.Agentic.Mcp;
using YuMes.Application;
using YuMes.Application.ProjectMcpServers.Commands;
using YuMes.Domain.Entities;
using YuMes.Domain.Enums;
using YuMes.Domain.Repositories;
using YuMes.Domain.Services;
using YuMes.Infrastructure;
using YuMes.Infrastructure.Persistence;
using YuMes.IntegrationTests.Repositories;

namespace YuMes.IntegrationTests.McpServers;

public sealed class StoredMcpCredentialProviderTests
{
    [PostgreSqlFact]
    public async Task Reads_project_credentials_from_fresh_database_state()
    {
        var project = Project.Create($"Project {Guid.NewGuid():N}");
        var other = Project.Create($"Other {Guid.NewGuid():N}");
        var server = McpServer.Create("Credential test", "https://example.org/mcp", McpAuthenticationType.BearerToken);

        var config = ProjectMcpServer.Create(project.Id, server.Id, true, "{}");
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        { ["ConnectionStrings:YuMes"] = Environment.GetEnvironmentVariable("YUMES_TEST_POSTGRES") }).Build();
        var services = new ServiceCollection();
        services.AddScoped<IApplicationContext>(_ => new TestContext(project.Id));
        services.AddApplication().AddInfrastructure(configuration);
        await using var provider = services.BuildServiceProvider();
        await using (var setup = provider.CreateAsyncScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<YuMesDbContext>();
            var protector = setup.ServiceProvider.GetRequiredService<ISecretProtector>();
            config.ConfigureCredential(protector.Protect("initial", $"mcp:{project.Id:D}:{server.Id:D}:{server.Endpoint}"), null);
            db.AddRange(project, other, server, config,
                ProjectMcpServer.Create(other.Id, server.Id, true, "{}"));
            await db.SaveChangesAsync();
        }
        try
        {
            await using var scope = provider.CreateAsyncScope();
            var credentials = scope.ServiceProvider.GetRequiredService<IMcpCredentialProvider>();
            var connection = new McpConnectionOptions(new Uri(server.Endpoint), server.Id.ToString("D"));
            Assert.Equal("initial", Assert.IsType<BearerCredential>(await credentials.GetCredentialAsync(connection)).Token);
            await using (var update = provider.CreateAsyncScope())
            {
                var handler = ActivatorUtilities.CreateInstance<SaveProjectMcpCredentialHandler>(update.ServiceProvider);
                Assert.False((await handler.Handle(new(project.Id, server.Id, true, "expired", null, null, null, null,
                    DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-1)), true), default)).Success);
                Assert.True((await handler.Handle(new(project.Id, server.Id, true, "rotated", null, null, null, null, null, true), default)).Success);
            }
            Assert.Equal("rotated", Assert.IsType<BearerCredential>(await credentials.GetCredentialAsync(connection)).Token);
            await using (var update = provider.CreateAsyncScope())
            {
                var handler = ActivatorUtilities.CreateInstance<RemoveProjectMcpCredentialHandler>(update.ServiceProvider);
                Assert.True((await handler.Handle(new(project.Id, server.Id, true, true), default)).Success);
            }
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => credentials.GetCredentialAsync(connection));
            await using var read = provider.CreateAsyncScope();
            var repo = read.ServiceProvider.GetRequiredService<IProjectMcpServerRepository>();
            Assert.Null((await repo.GetCredentialAsync(other.Id, server.Id, default))!.ProtectedCredential);
        }
        finally
        {
            await using var cleanup = provider.CreateAsyncScope();
            var db = cleanup.ServiceProvider.GetRequiredService<YuMesDbContext>();
            db.ProjectMcpServers.RemoveRange(db.ProjectMcpServers.Where(x => x.McpServerId == server.Id));
            await db.SaveChangesAsync();
            db.McpServers.Remove(server);
            db.Projects.RemoveRange(project, other);
            await db.SaveChangesAsync();
        }
    }

    private sealed record TestContext(Guid? ProjectId) : IApplicationContext
    {
        public Guid? UserId => null;
    }
}
