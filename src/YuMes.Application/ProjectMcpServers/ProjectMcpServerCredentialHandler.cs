using Mediator;
using YuMes.Application.McpServers;
using YuMes.Application.Tools.Mcp.Queries;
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
    public async Task<int> TestAsync(Guid projectId, Guid serverId, ISender sender, CancellationToken token)
    {
        var item = await projects.GetAsync(projectId, serverId, token);
        var server = await servers.GetByIdAsync(serverId, token);
        if (item is null || !item.IsEnabled || !item.HasCredential || server is null || !server.IsActive ||
            server.AuthenticationType == McpAuthenticationType.None)
            throw new UnauthorizedAccessException("Project credential is unavailable.");

        var credential = await StoredMcpCredentialProvider.ReadAsync(projects, protector, projectId, serverId,
            new Uri(server.Endpoint), token);
        var tools = await sender.Send(new DiscoverMcpToolsQuery(server.Endpoint, server.AuthenticationType, null,
            item.ExpiresAtUtc) { Credential = credential }, token);
        return tools.Count;
    }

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
