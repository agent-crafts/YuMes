using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using YuMes.Domain.Entities;
using YuMes.Domain.Enums;
using YuMes.Domain.Repositories;
using YuMes.Infrastructure.Persistence;

namespace YuMes.Infrastructure.Tests.Persistence;

public sealed class McpCredentialAuthorizationIntegrationTests(PostgresFixture database) : IClassFixture<PostgresFixture>
{
    [PostgresFact]
    public async Task Credentials_are_project_scoped_and_revoked_when_integration_is_disabled()
    {
        await using var scope = database.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<YuMesDbContext>();
        var first = Project.Create($"Project {Guid.NewGuid():N}");
        var second = Project.Create($"Project {Guid.NewGuid():N}");
        var server = McpServer.Create($"MCP {Guid.NewGuid():N}", "https://mcp.example.test",
            McpAuthenticationType.BearerToken);
        context.AddRange(first, second, server);
        await context.SaveChangesAsync();

        var firstConfig = ProjectMcpServer.Create(first.Id, server.Id, true, "{}");
        firstConfig.ConfigureCredential("first-test-ciphertext", null);
        var secondConfig = ProjectMcpServer.Create(second.Id, server.Id, true, "{}");
        secondConfig.ConfigureCredential("second-test-ciphertext", null);
        context.AddRange(firstConfig, secondConfig);
        await context.SaveChangesAsync();

        var repository = scope.ServiceProvider.GetRequiredService<IProjectMcpServerRepository>();
        var token = CancellationToken.None;
        Assert.NotNull(await repository.GetCredentialAsync(first.Id, server.Id, token));
        Assert.NotNull(await repository.GetCredentialAsync(second.Id, server.Id, token));
        Assert.Null(await repository.GetCredentialAsync(Guid.NewGuid(), server.Id, token));

        await using (var updateScope = database.Services.CreateAsyncScope())
        {
            var update = updateScope.ServiceProvider.GetRequiredService<YuMesDbContext>();
            var config = await update.ProjectMcpServers.SingleAsync(item => item.Id == firstConfig.Id);
            config.Update(false, config.Settings);
            await update.SaveChangesAsync();
        }

        Assert.Null(await repository.GetCredentialAsync(first.Id, server.Id, token));
        Assert.NotNull(await repository.GetCredentialAsync(second.Id, server.Id, token));

        await using (var updateScope = database.Services.CreateAsyncScope())
        {
            var update = updateScope.ServiceProvider.GetRequiredService<YuMesDbContext>();
            var integration = await update.McpServers.SingleAsync(item => item.Id == server.Id);
            integration.SoftDelete();
            await update.SaveChangesAsync();
        }

        Assert.Null(await repository.GetCredentialAsync(first.Id, server.Id, token));
        Assert.Null(await repository.GetCredentialAsync(second.Id, server.Id, token));
    }
}
