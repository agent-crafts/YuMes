using YuMes.Agentic.Mcp.Authentication;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using YuMes.Agentic.Mcp;
using YuMes.Application;
using YuMes.Domain.Entities;
using YuMes.Domain.Repositories;
using YuMes.Domain.Services;
using YuMes.Infrastructure;
using YuMes.Infrastructure.Persistence;
using YuMes.IntegrationTests.Repositories;

namespace YuMes.IntegrationTests.McpServers;

public sealed class StoredMcpCredentialProviderTests
{
    [PostgreSqlFact]
    public async Task Reads_rotated_and_removed_credentials_from_fresh_database_state()
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:YuMes"] = Environment.GetEnvironmentVariable("YUMES_TEST_POSTGRES")
        }).Build();
        await using var provider = new ServiceCollection()
            .AddApplication()
            .AddInfrastructure(configuration)
            .BuildServiceProvider();

        var endpoint = $"https://mcp-{Guid.NewGuid():N}.example.org/mcp";
        var server = McpServer.Create("Credential refresh test", endpoint);
        var credentialReference = server.Id.ToString("D");
        var connection = new McpConnectionOptions(new Uri(endpoint), credentialReference);
        var initialToken = "initial-token";
        var rotatedToken = "rotated-token";

        await using (var setup = provider.CreateAsyncScope())
        {
            var protector = setup.ServiceProvider.GetRequiredService<ISecretProtector>();
            server.ConfigureBearerAuthentication(
                protector.Protect(initialToken, $"mcp:{server.Id:D}:{endpoint}"), null);
            var servers = setup.ServiceProvider.GetRequiredService<IMcpServerRepository>();
            servers.Add(server);
            await setup.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChangesAsync();
        }

        try
        {
            await using var agentRun = provider.CreateAsyncScope();
            var credentials = agentRun.ServiceProvider.GetRequiredService<IMcpCredentialProvider>();
            var agentServers = agentRun.ServiceProvider.GetRequiredService<IMcpServerRepository>();

            Assert.NotNull(await agentServers.GetByIdAsync(server.Id));
            Assert.Equal(initialToken, Assert.IsType<BearerCredential>(await credentials.GetCredentialAsync(connection)).Token);

            var parallelTokens = await Task.WhenAll(Enumerable.Range(0, 16)
                .Select(async _ => Assert.IsType<BearerCredential>(await credentials.GetCredentialAsync(connection)).Token));
            Assert.All(parallelTokens, value => Assert.Equal(initialToken, value));

            await UpdateCredential(rotatedToken);

            Assert.Equal(rotatedToken, Assert.IsType<BearerCredential>(await credentials.GetCredentialAsync(connection)).Token);
            var rotatedTokens = await Task.WhenAll(Enumerable.Range(0, 16)
                .Select(async _ => Assert.IsType<BearerCredential>(await credentials.GetCredentialAsync(connection)).Token));
            Assert.All(rotatedTokens, value => Assert.Equal(rotatedToken, value));

            await RemoveCredential();

            await Assert.ThrowsAsync<UnauthorizedAccessException>(
                () => credentials.GetCredentialAsync(connection));
        }
        finally
        {
            await using var cleanup = provider.CreateAsyncScope();
            var servers = cleanup.ServiceProvider.GetRequiredService<IMcpServerRepository>();
            var saved = await servers.GetByIdAsync(server.Id);
            if (saved is not null)
            {
                servers.Remove(saved);
                await cleanup.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChangesAsync();
            }
        }

        async Task UpdateCredential(string token)
        {
            await using var scope = provider.CreateAsyncScope();
            var services = scope.ServiceProvider;
            var servers = services.GetRequiredService<IMcpServerRepository>();
            var saved = await servers.GetByIdAsync(server.Id);
            Assert.NotNull(saved);
            var protector = services.GetRequiredService<ISecretProtector>();
            saved.ConfigureBearerAuthentication(
                protector.Protect(token, $"mcp:{server.Id:D}:{endpoint}"), null);
            servers.Update(saved);
            await services.GetRequiredService<IUnitOfWork>().SaveChangesAsync();
        }

        async Task RemoveCredential()
        {
            await using var scope = provider.CreateAsyncScope();
            var services = scope.ServiceProvider;
            var servers = services.GetRequiredService<IMcpServerRepository>();
            var saved = await servers.GetByIdAsync(server.Id);
            Assert.NotNull(saved);
            saved.RemoveCredential();
            servers.Update(saved);
            await services.GetRequiredService<IUnitOfWork>().SaveChangesAsync();
        }
    }
}
