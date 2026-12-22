using Microsoft.EntityFrameworkCore;
using YuMes.Domain.Entities;
using YuMes.Domain.Enums;
using Z.EntityFramework.Plus;
using YuMes.Domain.Repositories;
using YuMes.Infrastructure.Persistence;

namespace YuMes.Infrastructure.Repositories;

internal sealed class DepartmentRepository(YuMesDbContext context) : GenericRepository<Department>(context), IDepartmentRepository
{
    public async Task<IReadOnlyList<DepartmentSummary>> ListAsync(CancellationToken token) =>
        await context.Departments.AsNoTracking().OrderBy(d => d.Name).ThenBy(d => d.Id)
            .Select(d => new DepartmentSummary(d.Id, d.Name, d.Description,
                context.Set<Agent>().Count(a => a.DepartmentId == d.Id))).ToListAsync(token);

    public Task<DepartmentProfile?> GetProfileAsync(Guid id, CancellationToken token) =>
        context.Departments.AsNoTracking().Where(d => d.Id == id)
            .Select(d => new DepartmentProfile(d.Id, d.Name, d.Description,
                context.Agents.Where(a => a.DepartmentId == d.Id)
                    .OrderBy(a => a.Name).ThenBy(a => a.Id)
                    .Select(a => new DepartmentAgentSummary(a.Id, a.Name, a.Role,
                        a.Versions.Where(v => v.Status == AgentVersionStatus.Active).Select(v => (int?)v.VersionNumber).FirstOrDefault(),
                        a.Versions.Where(v => v.Status == AgentVersionStatus.Active).Select(v => v.Model).FirstOrDefault()))
                    .ToList()))
            .SingleOrDefaultAsync(token);

    public Task<DepartmentSaveResult> CreateAsync(Department department, CancellationToken token)
    {
        Add(department);
        return Task.FromResult(DepartmentSaveResult.Saved);
    }

    public async Task<DepartmentSaveResult> UpdateAsync(Guid id, string name, string? description, CancellationToken token)
    {
        var department = await SingleOrDefaultAsync(d => d.Id == id, token);
        if (department is null) return DepartmentSaveResult.NotFound;
        department.Update(name, description);
        return DepartmentSaveResult.Saved;
    }

    public async Task<DepartmentSaveResult> DeleteAsync(Guid id, CancellationToken token)
    {
        var departments = context.Departments.Where(d => d.Id == id).Future();
        var members = context.TeamMembers.Where(m => m.DepartmentId == id).DeferredAny().FutureValue();
        var department = (await departments.ToListAsync(token)).SingleOrDefault();
        if (department is null) return DepartmentSaveResult.NotFound;
        if (await context.Set<Agent>().AnyAsync(a => a.DepartmentId == id, token)) return DepartmentSaveResult.HasMembers;
        if (members.Value) return DepartmentSaveResult.HasMembers;
        department.SoftDelete();
        return DepartmentSaveResult.Saved;
    }
}
