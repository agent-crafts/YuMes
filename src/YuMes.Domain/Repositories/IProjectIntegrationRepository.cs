using YuMes.Domain.Entities;

namespace YuMes.Domain.Repositories;

public sealed record ProjectIntegrationItem(Guid ServerId, string Name, string Icon, bool ServerEnabled,
    bool IsEnabled, string Settings);

public interface IProjectIntegrationRepository
{
    Task<IReadOnlyList<ProjectIntegrationItem>> ListAsync(Guid projectId, CancellationToken token);
    Task<ProjectIntegrationItem?> GetAsync(Guid projectId, Guid serverId, CancellationToken token);
    Task<bool> SetAsync(Guid projectId, Guid serverId, bool enabled, string settings, CancellationToken token);
}
