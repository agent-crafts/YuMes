using Microsoft.EntityFrameworkCore;
using YuMes.Domain.Entities;
using YuMes.Domain.Enums;
using YuMes.Domain.Repositories;
using YuMes.Infrastructure.Persistence;

namespace YuMes.Infrastructure.Repositories;

internal sealed class ProjectToolRepository(YuMesDbContext context) : IProjectToolRepository
{
    public async Task<IReadOnlyDictionary<Guid, ToolStatus>> ListStatusesAsync(Guid projectId, CancellationToken token) =>
        await context.ProjectTools.AsNoTracking().Where(x => x.ProjectId == projectId)
            .ToDictionaryAsync(x => x.ToolId, x => x.Status, token);

    public Task<ProjectTool?> GetTrackedAsync(Guid projectId, Guid toolId, CancellationToken token) =>
        context.ProjectTools.SingleOrDefaultAsync(x => x.ProjectId == projectId && x.ToolId == toolId, token);

    public async Task RemoveForToolAsync(Guid toolId, CancellationToken token) =>
        context.ProjectTools.RemoveRange(await context.ProjectTools.Where(x => x.ToolId == toolId).ToListAsync(token));

    public void Add(ProjectTool tool) => context.ProjectTools.Add(tool);
}
