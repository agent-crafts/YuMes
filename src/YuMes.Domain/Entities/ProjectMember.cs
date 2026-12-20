using YuMes.Domain.Enums;

namespace YuMes.Domain.Entities;

public sealed class ProjectMember : Base
{
    private ProjectMember(Guid projectId, Guid userId, UserRole role)
    {
        ProjectId = projectId != Guid.Empty ? projectId : throw new ArgumentException("A project identifier is required.", nameof(projectId));
        UserId = userId != Guid.Empty ? userId : throw new ArgumentException("A user identifier is required.", nameof(userId));
        SetRole(role);
    }

    public Guid ProjectId { get; private set; }
    public Guid UserId { get; private set; }
    public UserRole Role { get; private set; } = UserRole.User;

    public static ProjectMember Create(Guid projectId, Guid userId, UserRole role = UserRole.User)
        => new(projectId, userId, role);

    public void SetRole(UserRole role)
    {
        if (role is not (UserRole.User or UserRole.ProjectManager))
            throw new ArgumentOutOfRangeException(nameof(role), "Project roles must be User or ProjectManager.");
        if (Role == role) return;
        Role = role;
        MarkUpdated();
    }
}
