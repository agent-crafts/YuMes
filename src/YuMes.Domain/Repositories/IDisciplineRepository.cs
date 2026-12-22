using YuMes.Domain.Entities;
using YuMes.Domain.Enums;

namespace YuMes.Domain.Repositories;

public interface IDisciplineRepository : IGenericRepository<Discipline>
{
    Task<IReadOnlyList<DisciplineSummary>> ListAsync(CancellationToken token);
    Task<DisciplineProfile?> GetProfileAsync(Guid id, CancellationToken token);
    Task<DisciplineSaveResult> CreateAsync(Discipline discipline, CancellationToken token);
    Task<DisciplineSaveResult> UpdateAsync(Guid id, string name, string? description, CancellationToken token);
    Task<DisciplineSaveResult> DeleteAsync(Guid id, CancellationToken token);
}

public enum DisciplineSaveResult { Saved, NotFound, HasMembers, Conflict, ConfirmationMismatch }

public sealed record DisciplineProfile(Guid Id, string Name, string? Description, IReadOnlyList<DisciplineAgentSummary> Agents);

/// <summary>Workspace catalog membership, independent of project availability.</summary>
public sealed record DisciplineAgentSummary(Guid Id, string Name, int? ActiveVersionNumber, string? ActiveModel);
