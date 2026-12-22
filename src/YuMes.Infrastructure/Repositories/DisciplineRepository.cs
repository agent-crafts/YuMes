using Microsoft.EntityFrameworkCore;
using YuMes.Domain.Entities;
using YuMes.Domain.Enums;
using Z.EntityFramework.Plus;
using YuMes.Domain.Repositories;
using YuMes.Infrastructure.Persistence;

namespace YuMes.Infrastructure.Repositories;

internal sealed class DisciplineRepository(YuMesDbContext context) : GenericRepository<Discipline>(context), IDisciplineRepository
{
    public async Task<IReadOnlyList<DisciplineSummary>> ListAsync(CancellationToken token) =>
        await context.Disciplines.AsNoTracking().OrderBy(d => d.Name).ThenBy(d => d.Id)
            .Select(d => new DisciplineSummary(d.Id, d.Name, d.Description,
                context.Set<Agent>().Count(a => a.DisciplineId == d.Id))).ToListAsync(token);

    public Task<DisciplineProfile?> GetProfileAsync(Guid id, CancellationToken token) =>
        context.Disciplines.AsNoTracking().Where(d => d.Id == id)
            .Select(d => new DisciplineProfile(d.Id, d.Name, d.Description,
                context.Agents.Where(a => a.DisciplineId == d.Id)
                    .OrderBy(a => a.Name).ThenBy(a => a.Id)
                    .Select(a => new DisciplineAgentSummary(a.Id, a.Name,
                        a.Versions.Where(v => v.Status == AgentVersionStatus.Active).Select(v => (int?)v.VersionNumber).FirstOrDefault(),
                        a.Versions.Where(v => v.Status == AgentVersionStatus.Active).Select(v => v.Model).FirstOrDefault()))
                    .ToList()))
            .SingleOrDefaultAsync(token);

    public Task<DisciplineSaveResult> CreateAsync(Discipline discipline, CancellationToken token)
    {
        Add(discipline);
        return Task.FromResult(DisciplineSaveResult.Saved);
    }

    public async Task<DisciplineSaveResult> UpdateAsync(Guid id, string name, string? description, CancellationToken token)
    {
        var discipline = await SingleOrDefaultAsync(d => d.Id == id, token);
        if (discipline is null) return DisciplineSaveResult.NotFound;
        discipline.Update(name, description);
        return DisciplineSaveResult.Saved;
    }

    public async Task<DisciplineSaveResult> DeleteAsync(Guid id, CancellationToken token)
    {
        var disciplines = context.Disciplines.Where(d => d.Id == id).Future();
        var members = context.TeamMembers.Where(m => m.DisciplineId == id).DeferredAny().FutureValue();
        var discipline = (await disciplines.ToListAsync(token)).SingleOrDefault();
        if (discipline is null) return DisciplineSaveResult.NotFound;
        if (await context.Set<Agent>().AnyAsync(a => a.DisciplineId == id, token)) return DisciplineSaveResult.HasMembers;
        if (members.Value) return DisciplineSaveResult.HasMembers;
        discipline.SoftDelete();
        return DisciplineSaveResult.Saved;
    }
}
