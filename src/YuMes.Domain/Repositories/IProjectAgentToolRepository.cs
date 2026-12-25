using YuMes.Domain.Entities;
using YuMes.Domain.Enums;

namespace YuMes.Domain.Repositories;

public interface IProjectAgentToolRepository
{
    Task<IReadOnlyDictionary<Guid, ToolStatus>> ListStatusesAsync(Guid projectAgentId, CancellationToken token);
    Task<ProjectAgentTool?> GetTrackedAsync(Guid projectAgentId, Guid toolId, CancellationToken token);
    Task RemoveForToolAsync(Guid toolId, CancellationToken token);
    void Add(ProjectAgentTool tool);
}
