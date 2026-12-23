using YuMes.Domain.Entities;
using YuMes.Domain.Enums;

namespace YuMes.Domain.Repositories;

public interface IAgentRepository : IGenericRepository<Agent>
{
    Task<Agent?> GetIdentityByIdAsync(Guid id, CancellationToken token = default) => throw new NotSupportedException();
    Task<AgentVersionSummary?> GetActiveVersionSummaryAsync(Guid agentId, CancellationToken token = default) => throw new NotSupportedException();
    Task<IReadOnlyList<ProjectAgentSummary>> ListForProjectAsync(Guid projectId, CancellationToken token) => throw new NotSupportedException();
    Task<IReadOnlyList<AgentSummary>> ListAsync(CancellationToken token);
    Task<IReadOnlyList<AgentSummary>> SearchAsync(string query, CancellationToken token) => throw new NotSupportedException();
    Task<bool> ExistAllAsync(IReadOnlyCollection<Guid> ids, CancellationToken token = default);
    Task<bool> ArchiveActiveVersionAsync(AgentVersion? previous, CancellationToken token);
}

/// <summary>Catalog identity with availability projected for the current project (disabled when unassigned).</summary>
public sealed record AgentVersionSummary(int VersionNumber, string Instructions, string Model, decimal Temperature, DateTimeOffset? ActivatedAtUtc);
public sealed record AgentSummary(Guid Id, string Name, string DisciplineName, AgentStatus Status, int? ActiveVersionNumber, string? ActiveModel, string? Description = null);

public enum AgentSaveResult { Saved, NotFound, DuplicateName, Conflict, InvalidTransition, ConfirmationMismatch, InvalidDiscipline }
public sealed record ProjectAgentSummary(Guid Id, string Name, string DisciplineName, AgentStatus Status, int? ActiveVersionNumber, int ActiveToolCount, string? ActiveModel = null);
