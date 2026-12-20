using YuMes.Agentic.Mcp.Authentication;
using YuMes.Application.McpServers.Helpers;
using YuMes.Domain.Enums;
using YuMes.Domain.Extensions;
using YuMes.Domain.Repositories;
using YuMes.Domain.Services;

namespace YuMes.Application.ProjectMcpServers;

public sealed class ProjectMcpServerCredentialHandler(IProjectMcpServerRepository projects,
    IMcpServerRepository servers, ISecretProtector protector, IUnitOfWork work)
{
    public Task<bool> SaveAsync(Guid projectId, Guid serverId, McpCredential credential,
        DateTimeOffset? expiresAtUtc, CancellationToken token) =>
        work.ExecuteAsync(async ct =>
        {
            var server = await servers.GetByIdAsync(serverId, ct);
            var config = await projects.GetTrackedAsync(projectId, serverId, ct);
            if (server is null || config is null || !server.IsActive ||
                !McpCredentialValidation.IsValid(server.AuthenticationType, credential, expiresAtUtc))
                return false;
            var endpoint = new Uri(server.Endpoint);
            var protectedCredential = McpCredentialProtection.Protect(protector, projectId, serverId,
                endpoint.AbsoluteUri, server.AuthenticationType, credential);
            config.ConfigureCredential(protectedCredential, expiresAtUtc);
            return true;
        }, true, _ => false, token);

    public Task<bool> RemoveAsync(Guid projectId, Guid serverId, CancellationToken token) =>
        work.ExecuteAsync(async ct =>
        {
            var config = await projects.GetTrackedAsync(projectId, serverId, ct);
            if (config is null) return false;
            config.RemoveCredential();
            return true;
        }, true, _ => false, token);
}
