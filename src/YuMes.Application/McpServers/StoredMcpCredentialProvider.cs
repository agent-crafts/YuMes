using System.Security.Cryptography;
using System.Text.Json;
using YuMes.Agentic.Mcp.Authentication;
using YuMes.Agentic.Mcp;
using YuMes.Domain.Enums;
using YuMes.Domain.Repositories;
using YuMes.Domain.Services;

namespace YuMes.Application.McpServers;

internal sealed class StoredMcpCredentialProvider(
    IProjectMcpServerRepository servers,
    YuMes.Domain.Services.IApplicationContext application,
    ISecretProtector protector,
    IUserRepository? users = null,
    IProjectRepository? projects = null) : IMcpCredentialProvider
{
    private const string UnavailableCredential = "MCP credential is unavailable or unauthorized.";

    public async Task<McpCredential> GetCredentialAsync(
        McpConnectionOptions connection,
        CancellationToken cancellationToken = default)
    {
        var parts = connection.CredentialReference?.Split(':');
        if (parts is null || parts.Length is < 1 or > 2 || !Guid.TryParse(parts[^1], out var serverId))
            throw new UnauthorizedAccessException("Invalid MCP credential reference.");

        Guid projectId;
        if (parts.Length == 2)
        {
            if (!Guid.TryParse(parts[0], out projectId) || projectId == Guid.Empty || application.UserId is not Guid userId || users is null || projects is null)
                throw new UnauthorizedAccessException(UnavailableCredential);
            var user = await users.GetByIdAsync(userId, cancellationToken);
            if (user is null || !user.IsActive ||
                (user.Role != UserRole.Owner && !await projects.IsAssignedAsync(projectId, userId, cancellationToken)))
                throw new UnauthorizedAccessException(UnavailableCredential);
        }
        else if (application.ProjectId is Guid selectedProjectId)
            projectId = selectedProjectId;
        else
            throw new UnauthorizedAccessException(UnavailableCredential);
        return await ReadAsync(servers, protector, projectId, serverId, connection.Endpoint, cancellationToken);
    }

    internal static async Task<McpCredential> ReadAsync(IProjectMcpServerRepository servers, ISecretProtector protector,
        Guid projectId, Guid serverId, Uri expectedEndpoint, CancellationToken cancellationToken)
    {
        var server = await servers.GetCredentialAsync(projectId, serverId, cancellationToken);
        var endpoint = expectedEndpoint.AbsoluteUri;

        if (server is null ||
            server.AuthenticationType is not (
                McpAuthenticationType.BearerToken or McpAuthenticationType.Basic or McpAuthenticationType.ApiKey) ||
            server.ProtectedCredential is null ||
            server.ExpiresAtUtc <= DateTimeOffset.UtcNow ||
            !Uri.TryCreate(server.Endpoint, UriKind.Absolute, out var storedEndpoint) ||
            !string.Equals(storedEndpoint.AbsoluteUri, endpoint, StringComparison.Ordinal))
            throw new UnauthorizedAccessException(UnavailableCredential);

        try
        {
            var purpose = $"mcp:{projectId:D}:{serverId:D}:{endpoint}";
            if (server.AuthenticationType == McpAuthenticationType.BearerToken)
                return new BearerCredential(protector.Unprotect(server.ProtectedCredential, purpose));

            var payload = protector.Unprotect(server.ProtectedCredential, $"{purpose}:{server.AuthenticationType}");
            return server.AuthenticationType switch
            {
                McpAuthenticationType.Basic => JsonSerializer.Deserialize<BasicCredential>(payload)
                    ?? throw new UnauthorizedAccessException(UnavailableCredential),
                McpAuthenticationType.ApiKey => JsonSerializer.Deserialize<ApiKeyCredential>(payload)
                    ?? throw new UnauthorizedAccessException(UnavailableCredential),
                _ => throw new UnauthorizedAccessException(UnavailableCredential)
            };
        }
        catch (Exception ex) when (ex is CryptographicException or JsonException)
        {
            throw new UnauthorizedAccessException(UnavailableCredential);
        }
    }
}
