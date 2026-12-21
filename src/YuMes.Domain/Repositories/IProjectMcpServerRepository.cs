using YuMes.Domain.Entities;
using YuMes.Domain.Enums;

namespace YuMes.Domain.Repositories;

public sealed record ProjectMcpServerItem(Guid ServerId, string Name, string Icon,
    bool IsEnabled, string Settings, McpAuthenticationType AuthenticationType, bool HasCredential, DateTimeOffset? ExpiresAtUtc)
{
    public string Endpoint { get; init; } = string.Empty;
    /// <summary>Non-deleted MCP tools with an active grant for this project.</summary>
    public int ToolCount { get; init; }
}

public interface IProjectMcpServerRepository
{
    Task<IReadOnlyList<ProjectMcpServerItem>> ListAsync(Guid projectId, CancellationToken token);
    Task<ProjectMcpServerItem?> GetAsync(Guid projectId, Guid serverId, CancellationToken token);
    Task<ProjectMcpServer?> GetTrackedAsync(Guid projectId, Guid serverId, CancellationToken token);
    Task<ProjectMcpServerCredential?> GetCredentialAsync(Guid projectId, Guid serverId, CancellationToken token);
    Task ClearCredentialsAsync(Guid serverId, CancellationToken token);
    Task<bool> SetAsync(Guid projectId, Guid serverId, bool enabled, string settings, CancellationToken token);
}
