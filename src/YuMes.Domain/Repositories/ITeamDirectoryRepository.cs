using YuMes.Domain.Enums;
using YuMes.Domain.Entities;

namespace YuMes.Domain.Repositories;

public interface ITeamDirectoryRepository : IGenericRepository<TeamMember>
{
    Task<string?> GetAdditionalInstructionsAsync(Guid id, CancellationToken token);
    Task<TeamDirectoryResult> ListAsync(CancellationToken token);
    Task<TeamMemberSaveResult> CreateAsync(TeamMember member, Guid? reportsToId, CancellationToken token);
    Task<TeamMemberSaveResult> UpdateAsync(Guid id, TeamMember member, Guid? reportsToId, CancellationToken token);
    Task<TeamMemberSaveResult> DeleteAsync(Guid id, CancellationToken token);
}

public sealed record DepartmentSummary(Guid Id, string Name, string? Description = null, int AgentCount = 0);
public sealed record TeamMemberSummary(Guid Id, string Name, string Icon, string AgentName, string? Description,
    Guid AgentId, Guid DepartmentId, Guid? ReportsToId, TeamMemberStatus Status);
public sealed record TeamDirectoryResult(IReadOnlyList<DepartmentSummary> Departments, IReadOnlyList<TeamMemberSummary> Members);

public enum TeamMemberSaveResult { Saved, NotFound, InvalidAgent, InvalidDepartment, InvalidReportingLine, HasReports, Conflict, ConfirmationMismatch }

