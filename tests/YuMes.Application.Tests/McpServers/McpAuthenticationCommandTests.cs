using System.Linq.Expressions;
using YuMes.Application.McpServers.Commands;
using YuMes.Domain.Entities;
using YuMes.Domain.Enums;
using YuMes.Domain.Repositories;
using YuMes.Domain.Services;

namespace YuMes.Application.Tests.McpServers;

public sealed class McpAuthenticationCommandTests
{
    [Fact]
    public async Task Saving_a_credential_does_not_require_a_connection_test()
    {
        var server = McpServer.Create("Test server", "https://example.org/mcp", McpAuthenticationType.BearerToken);
        var store = new TestStore(server);
        var command = new SaveMcpBearerTokenHandler(store, new TestProtector(), store);

        var result = await command.Handle(new SaveMcpBearerTokenCommand(server.Id, "test-token", null), CancellationToken.None);

        Assert.Equal(McpAuthenticationResult.Success, result);
        Assert.Equal(1, store.Transactions);
        Assert.Equal(1, store.Saves);
        Assert.Equal(McpAuthenticationType.BearerToken, server.AuthenticationType);
        Assert.Equal(TestProtector.ProtectedCredential, server.ProtectedCredential);
        Assert.False(server.IsEnabled);
    }

    [Fact]
    public async Task Invalid_credential_is_not_saved()
    {
        var server = McpServer.Create("Test server", "https://example.org/mcp", McpAuthenticationType.BearerToken);
        var store = new TestStore(server);
        var command = new SaveMcpBearerTokenHandler(store, new TestProtector(), store);

        var result = await command.Handle(new SaveMcpBearerTokenCommand(server.Id, "", null), CancellationToken.None);

        Assert.Equal(McpAuthenticationResult.InvalidSettings, result);
        Assert.Equal(0, store.Saves);
        Assert.Null(server.ProtectedCredential);
    }

    [Fact]
    public async Task Removing_a_credential_from_an_anonymous_server_does_not_save()
    {
        var server = McpServer.Create("Test server", "https://example.org/mcp");
        var store = new TestStore(server);
        var command = new RemoveMcpCredentialHandler(store, store);

        var result = await command.Handle(new RemoveMcpCredentialCommand(server.Id), CancellationToken.None);

        Assert.Equal(McpAuthenticationResult.InvalidSettings, result);
        Assert.Equal(1, store.Transactions);
        Assert.Equal(0, store.Saves);
    }

    private sealed class TestProtector : ISecretProtector
    {
        public const string ProtectedCredential = "protected-test-token";

        public string Protect(string secret, string purpose) => ProtectedCredential;

        public string Unprotect(string protectedSecret, string purpose) => throw new NotSupportedException();
    }

    private sealed class TestStore(McpServer server) : IMcpServerRepository, IUnitOfWork
    {
        public bool InTransaction { get; private set; }
        public int Transactions { get; private set; }
        public int Saves { get; private set; }

        public async Task<TResult> ExecuteInTransactionAsync<TResult>(
            Func<CancellationToken, Task<TResult>> operation,
            Func<TResult, bool> succeeded,
            Func<PersistenceFailure, TResult> onFailure,
            CancellationToken token = default)
        {
            Transactions++;
            InTransaction = true;

            try
            {
                var savesBefore = Saves;
                var result = await operation(token);
                Assert.Equal(succeeded(result) ? 1 : 0, Saves - savesBefore);
                return result;
            }
            finally
            {
                InTransaction = false;
            }
        }

        public Task<int> SaveChangesAsync(CancellationToken token = default)
        {
            Assert.True(InTransaction);
            return Task.FromResult(++Saves);
        }

        public Task<string?> GetEndpointAsync(Guid id, CancellationToken token)
        {
            Assert.False(InTransaction);
            return Task.FromResult(id == server.Id ? server.Endpoint : null);
        }

        public Task<McpServerCredential?> GetCredentialAsync(Guid id, CancellationToken token) =>
            throw new NotSupportedException();

        public Task<McpServer?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        {
            Assert.True(InTransaction);
            return Task.FromResult(id == server.Id ? server : null);
        }

        public Task<McpServer?> SingleOrDefaultAsync(
            Expression<Func<McpServer, bool>> predicate, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<IReadOnlyList<McpServer>> ListAsync(
            int skip = 0, int take = 50, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<IReadOnlyList<McpServer>> ListByStatusAsync(bool? enabled, CancellationToken token) =>
            throw new NotSupportedException();

        public void Add(McpServer entity) => throw new NotSupportedException();
        public void Update(McpServer entity) => throw new NotSupportedException();
        public void Remove(McpServer entity) => throw new NotSupportedException();
    }
}
