using YuMes.Domain.Entities;

namespace YuMes.Domain.Repositories;

public sealed record ProjectMcpServerItem(Guid ServerId, string Name, string Icon, bool ServerEnabled,
    bool IsEnabled, string Settings);

public interface IProjectMcpServerRepository
{
    Task<IReadOnlyList<ProjectMcpServerItem>> ListAsync(Guid projectId, CancellationToken token);
    Task<ProjectMcpServerItem?> GetAsync(Guid projectId, Guid serverId, CancellationToken token);
    Task<bool> SetAsync(Guid projectId, Guid serverId, bool enabled, string settings, CancellationToken token);
}
