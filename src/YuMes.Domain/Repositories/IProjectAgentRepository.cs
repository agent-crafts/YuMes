using YuMes.Domain.Entities;
using YuMes.Domain.Enums;

namespace YuMes.Domain.Repositories;

public interface IProjectAgentRepository
{
    Task<IReadOnlyDictionary<Guid, AgentStatus>> ListStatusesAsync(Guid projectId, CancellationToken token);
    Task<ProjectAgent?> GetTrackedAsync(Guid projectId, Guid agentId, CancellationToken token);
    Task<AgentStatus> GetStatusAsync(Guid projectId, Guid agentId, CancellationToken token);
    Task<bool> IsEnabledForUserAsync(Guid projectId, Guid agentId, Guid userId, CancellationToken token);
    void Add(ProjectAgent agent);
}
