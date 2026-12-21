using YuMes.Domain.Entities;
using YuMes.Domain.Enums;

namespace YuMes.Domain.Repositories;

public interface IProjectToolRepository
{
    Task<IReadOnlyDictionary<Guid, ToolStatus>> ListStatusesAsync(Guid projectId, CancellationToken token);
    Task<ProjectTool?> GetTrackedAsync(Guid projectId, Guid toolId, CancellationToken token);
    Task RemoveForToolAsync(Guid toolId, CancellationToken token);
    void Add(ProjectTool tool);
}
