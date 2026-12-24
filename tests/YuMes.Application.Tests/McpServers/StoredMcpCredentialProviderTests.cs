using System.Security.Cryptography;
using Microsoft.Extensions.DependencyInjection;
using YuMes.Agentic.Mcp;
using YuMes.Agentic.Mcp.Authentication;
using YuMes.Application;
using YuMes.Application.Tests.Agents;
using YuMes.Domain.Enums;
using YuMes.Domain.Repositories;
using YuMes.Domain.Services;

namespace YuMes.Application.Tests.McpServers;

public sealed class StoredMcpCredentialProviderTests
{
    private static readonly Guid ProjectId = Guid.NewGuid();
    private static readonly Guid ServerId = Guid.NewGuid();
    private static readonly Uri Endpoint = new("https://mcp.example.test/mcp");

    [Theory]
    [InlineData(null, McpAuthenticationType.BearerToken, "ciphertext", null)]
    [InlineData("https://mcp.example.test/mcp", McpAuthenticationType.BearerToken, null, null)]
    [InlineData("https://mcp.example.test/mcp", McpAuthenticationType.BearerToken, "ciphertext", "expired")]
    [InlineData("not a URL", McpAuthenticationType.BearerToken, "ciphertext", null)]
    [InlineData("https://other.example.test/mcp", McpAuthenticationType.BearerToken, "ciphertext", null)]
    [InlineData("https://mcp.example.test/mcp", McpAuthenticationType.None, "ciphertext", null)]
    public async Task Rejects_missing_expired_invalid_or_mismatched_stored_credentials(
        string? endpoint,
        McpAuthenticationType authenticationType,
        string? protectedCredential,
        string? expiration)
    {
        var expiresAt = expiration == "expired"
            ? DateTimeOffset.UtcNow.AddMinutes(-1)
            : (DateTimeOffset?)null;
        var storedCredential = endpoint is null
            ? null
            : new ProjectMcpServerCredential(endpoint, authenticationType, protectedCredential, expiresAt);

        var error = await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            GetCredentialAsync(storedCredential, new TestSecretProtector("unused")));

        Assert.Equal("MCP credential is unavailable or unauthorized.", error.Message);
    }

    [Fact]
    public async Task Does_not_expose_invalid_protected_credential_payloads()
    {
        var storedCredential = new ProjectMcpServerCredential(
            Endpoint.AbsoluteUri,
            McpAuthenticationType.Basic,
            "ciphertext",
            null);

        var error = await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            GetCredentialAsync(storedCredential, new TestSecretProtector("not-json")));

        Assert.Equal("MCP credential is unavailable or unauthorized.", error.Message);
        Assert.Null(error.InnerException);
    }

    [Fact]
    public async Task Does_not_expose_credential_protection_failures()
    {
        var storedCredential = new ProjectMcpServerCredential(
            Endpoint.AbsoluteUri,
            McpAuthenticationType.BearerToken,
            "ciphertext",
            null);

        var error = await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            GetCredentialAsync(
                storedCredential,
                new TestSecretProtector(new CryptographicException("secret payload"))));

        Assert.Equal("MCP credential is unavailable or unauthorized.", error.Message);
        Assert.Null(error.InnerException);
    }

    [Fact]
    public async Task Rejects_an_invalid_credential_reference_without_repository_access()
    {
        var repositoryCalls = 0;
        var repository = TestProxy<IProjectMcpServerRepository>.Create((method, _) =>
        {
            repositoryCalls++;
            return method.Name == nameof(IProjectMcpServerRepository.GetCredentialAsync)
                ? Task.FromResult<ProjectMcpServerCredential?>(null)
                : throw new NotSupportedException(method.Name);
        });
        var error = await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => GetCredentialAsync(
                null,
                new TestSecretProtector("unused"),
                "invalid-reference",
                repository));

        Assert.Equal("Invalid MCP credential reference.", error.Message);
        Assert.Equal(0, repositoryCalls);
    }

    [Fact]
    public async Task Rejects_credentials_without_a_current_project()
    {
        var error = await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => GetCredentialAsync(
                null,
                new TestSecretProtector("unused"),
                applicationContext: new TestApplicationContext(null)));

        Assert.Equal("MCP credential is unavailable or unauthorized.", error.Message);
    }

    private static IProjectMcpServerRepository CreateRepository(ProjectMcpServerCredential? credential) =>
        TestProxy<IProjectMcpServerRepository>.Create((method, _) =>
            method.Name == nameof(IProjectMcpServerRepository.GetCredentialAsync)
                ? Task.FromResult(credential)
                : throw new NotSupportedException(method.Name));

    private static async Task<McpCredential> GetCredentialAsync(
        ProjectMcpServerCredential? credential,
        ISecretProtector protector,
        string? credentialReference = null,
        IProjectMcpServerRepository? repository = null,
        IApplicationContext? applicationContext = null)
    {
        var services = new ServiceCollection()
            .AddApplication()
            .AddSingleton(repository ?? CreateRepository(credential))
            .AddSingleton<IApplicationContext>(applicationContext ?? new TestApplicationContext(ProjectId))
            .AddSingleton(protector)
            .BuildServiceProvider();

        using (services)
        using (var scope = services.CreateScope())
        {
            var provider = scope.ServiceProvider.GetRequiredService<IMcpCredentialProvider>();
            return await provider.GetCredentialAsync(
                new McpConnectionOptions(Endpoint, credentialReference ?? ServerId.ToString("D")));
        }
    }

    private sealed class TestSecretProtector(string payload) : ISecretProtector
    {
        public TestSecretProtector(Exception error) : this(string.Empty)
        {
            Error = error;
        }

        private Exception? Error { get; }

        public string Protect(string secret, string purpose) => throw new NotSupportedException();

        public string Unprotect(string protectedSecret, string purpose)
        {
            if (Error is not null)
                throw Error;

            return payload;
        }
    }

    private sealed class TestApplicationContext(Guid? projectId) : IApplicationContext
    {
        public Guid? UserId => null;
        public Guid? ProjectId => projectId;
    }
}
