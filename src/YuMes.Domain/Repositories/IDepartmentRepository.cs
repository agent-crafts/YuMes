using YuMes.Domain.Entities;
using YuMes.Domain.Enums;

namespace YuMes.Domain.Repositories;

public interface IDepartmentRepository : IGenericRepository<Department>
{
    Task<IReadOnlyList<DepartmentSummary>> ListAsync(CancellationToken token);
    Task<DepartmentProfile?> GetProfileAsync(Guid id, CancellationToken token);
    Task<DepartmentSaveResult> CreateAsync(Department department, CancellationToken token);
    Task<DepartmentSaveResult> UpdateAsync(Guid id, string name, string? description, CancellationToken token);
    Task<DepartmentSaveResult> DeleteAsync(Guid id, CancellationToken token);
}

public enum DepartmentSaveResult { Saved, NotFound, HasMembers, Conflict, ConfirmationMismatch }

public sealed record DepartmentProfile(Guid Id, string Name, string? Description, IReadOnlyList<DepartmentAgentSummary> Agents);

/// <summary>Workspace catalog membership, independent of project availability.</summary>
public sealed record DepartmentAgentSummary(Guid Id, string Name, AgentRole Role, int? ActiveVersionNumber, string? ActiveModel);
