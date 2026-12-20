using YuMes.Domain.Entities;
using YuMes.Domain.Enums;

namespace YuMes.Domain.Repositories;

public interface IProjectRepository : IGenericRepository<Project>
{
    Task<IReadOnlyList<ProjectSummary>> ListAsync(CancellationToken token);
    Task<IReadOnlyList<ProjectSummary>> ListAssignedAsync(Guid userId, CancellationToken token);
    Task<ProjectSaveResult> CreateAsync(Project project, CancellationToken token);
    Task<ProjectSaveResult> UpdateAsync(Guid id, string name, string? description, string? logoUrl, CancellationToken token);
    Task<ProjectSaveResult> DeleteAsync(Guid id, CancellationToken token);
    Task<IReadOnlyList<ProjectMemberSummary>> ListMembersAsync(Guid projectId, CancellationToken token);
    Task<bool> IsAssignedAsync(Guid projectId, Guid userId, CancellationToken token);
    Task<bool> IsAnyManagerAsync(Guid userId, CancellationToken token);
    Task<bool> IsManagerAsync(Guid projectId, Guid userId, CancellationToken token);
    Task<ProjectSaveResult> AssignMemberAsync(Guid projectId, Guid userId, UserRole role, CancellationToken token);
    Task<ProjectSaveResult> SetMemberRoleAsync(Guid projectId, Guid userId, UserRole role, CancellationToken token);
    Task<ProjectSaveResult> RemoveMemberAsync(Guid projectId, Guid userId, CancellationToken token);
}

public sealed record ProjectSummary(Guid Id, string Name, string? Description, string? LogoUrl, Guid? ProjectManagerId = null);
public sealed record ProjectMemberSummary(Guid UserId, string DisplayName, string Email, string? PictureUrl = null, UserRole Role = UserRole.User);

public enum ProjectSaveResult
{
    Saved,
    NotFound,
    DuplicateName,
    Conflict,
    UserNotFound,
    InactiveUser,
    AlreadyAssigned,
    NotAssigned, ConfirmationMismatch, InvalidRole, ManagerRequired
}
