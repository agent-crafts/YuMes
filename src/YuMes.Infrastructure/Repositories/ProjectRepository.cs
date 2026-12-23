using Microsoft.EntityFrameworkCore;
using YuMes.Domain.Entities;
using YuMes.Domain.Enums;
using YuMes.Domain.Repositories;
using YuMes.Infrastructure.Persistence;
using Z.EntityFramework.Plus;

namespace YuMes.Infrastructure.Repositories;

internal sealed class ProjectRepository(YuMesDbContext context) : GenericRepository<Project>(context), IProjectRepository
{
    private IQueryable<ProjectSummary> Summaries(IQueryable<Project> projects) =>
        projects.AsNoTracking().OrderBy(p => p.Name).ThenBy(p => p.Id)
            .Select(p => new ProjectSummary(p.Id, p.Name, p.Description, p.LogoUrl, p.ProjectManagerId));

    public async Task<IReadOnlyList<ProjectSummary>> ListAsync(CancellationToken token) =>
        await Summaries(context.Projects).ToListAsync(token);

    public async Task<IReadOnlyList<ProjectSummary>> ListAssignedAsync(
        Guid userId,
        CancellationToken token) =>
        await Summaries(context.Projects.Where(p => context.ProjectMembers.Any(m => m.ProjectId == p.Id && m.UserId == userId)
            && context.Users.Any(u => u.Id == userId && u.IsActive))).ToListAsync(token);

    public override Task<Project?> GetByIdAsync(Guid id, CancellationToken token = default) =>
        context.Projects.AsNoTracking().SingleOrDefaultAsync(p => p.Id == id, token);

    public Task<ProjectSaveResult> CreateAsync(Project project, CancellationToken token)
    {
        Add(project);
        return Task.FromResult(ProjectSaveResult.Saved);
    }

    public async Task<ProjectSaveResult> UpdateAsync(
        Guid id,
        string name,
        string? description,
        string? logoUrl,
        CancellationToken token)
    {
        var project = await SingleOrDefaultAsync(p => p.Id == id, token);

        if (project is null)
        {
            return ProjectSaveResult.NotFound;
        }

        project.Update(name, description, logoUrl);
        return ProjectSaveResult.Saved;
    }

    public async Task<ProjectSaveResult> DeleteAsync(Guid id, CancellationToken token)
    {
        var project = await SingleOrDefaultAsync(p => p.Id == id, token);

        if (project is null)
        {
            return ProjectSaveResult.NotFound;
        }

        project.SoftDelete();
        return ProjectSaveResult.Saved;
    }

    public async Task<IReadOnlyList<ProjectMemberSummary>> ListMembersAsync(
        Guid projectId,
        CancellationToken token) =>
        await (from m in context.ProjectMembers.AsNoTracking()
               join p in context.Projects on m.ProjectId equals p.Id
               join u in context.Users on m.UserId equals u.Id
               where p.Id == projectId
               orderby u.DisplayName, u.Id
               select new ProjectMemberSummary(u.Id, u.DisplayName, u.Email, u.PictureUrl, m.Role)).ToListAsync(token);

    public Task<bool> IsAssignedAsync(Guid projectId, Guid userId, CancellationToken token) =>
        context.ProjectMembers.AnyAsync(m => m.ProjectId == projectId && m.UserId == userId
            && context.Projects.Any(p => p.Id == projectId)
            && context.Users.Any(u => u.Id == userId && u.IsActive), token);

    public Task<bool> IsAnyManagerAsync(Guid userId, CancellationToken token) =>
        context.Projects.AnyAsync(p => p.ProjectManagerId == userId
            && context.Users.Any(u => u.Id == userId && u.IsActive)
            && context.ProjectMembers.Any(m => m.ProjectId == p.Id && m.UserId == userId
                && m.Role == UserRole.ProjectManager), token);

    public Task<bool> IsManagerAsync(Guid projectId, Guid userId, CancellationToken token) =>
        context.Projects.AnyAsync(p => p.Id == projectId && p.ProjectManagerId == userId
            && context.Users.Any(u => u.Id == userId && u.IsActive)
            && context.ProjectMembers.Any(m => m.ProjectId == projectId && m.UserId == userId
                && m.Role == UserRole.ProjectManager), token);

    public Task<ProjectSaveResult> AssignMemberAsync(
        Guid projectId,
        Guid userId,
        UserRole role,
        CancellationToken token) =>
        SetMembershipAsync(projectId, userId, role, false, token);

    public Task<ProjectSaveResult> SetMemberRoleAsync(
        Guid projectId,
        Guid userId,
        UserRole role,
        CancellationToken token) =>
        SetMembershipAsync(projectId, userId, role, true, token);

    private async Task<ProjectSaveResult> SetMembershipAsync(
        Guid projectId,
        Guid userId,
        UserRole role,
        bool existing,
        CancellationToken token)
    {
        if (role is not (UserRole.User or UserRole.ProjectManager))
        {
            return ProjectSaveResult.InvalidRole;
        }

        var project = await context.Projects.SingleOrDefaultAsync(p => p.Id == projectId, token);

        if (project is null)
        {
            return ProjectSaveResult.NotFound;
        }

        var user = await context.Users
            .AsNoTracking()
            .SingleOrDefaultAsync(u => u.Id == userId, token);

        if (user is null)
        {
            return ProjectSaveResult.UserNotFound;
        }

        if (!user.IsActive)
        {
            return ProjectSaveResult.InactiveUser;
        }

        var member = await context.ProjectMembers
            .SingleOrDefaultAsync(m => m.ProjectId == projectId && m.UserId == userId, token);

        if (existing && member is null)
        {
            return ProjectSaveResult.NotAssigned;
        }

        if (!existing && member is not null)
        {
            return ProjectSaveResult.AlreadyAssigned;
        }

        if (role == UserRole.User && project.ProjectManagerId == userId)
        {
            return ProjectSaveResult.ManagerRequired;
        }

        if (role == UserRole.ProjectManager && project.ProjectManagerId != userId)
        {
            if (project.ProjectManagerId is Guid previous)
            {
                var former = await context.ProjectMembers
                    .SingleOrDefaultAsync(m => m.ProjectId == projectId && m.UserId == previous, token);
                former?.SetRole(UserRole.User);
            }

            project.AssignProjectManager(userId);
        }

        if (member is null)
        {
            context.ProjectMembers.Add(ProjectMember.Create(projectId, userId, role));
        }
        else
        {
            member.SetRole(role);
        }

        return ProjectSaveResult.Saved;
    }

    public async Task<ProjectSaveResult> RemoveMemberAsync(
        Guid projectId,
        Guid userId,
        CancellationToken token)
    {
        var projects = context.Projects.Where(p => p.Id == projectId).Future();
        var memberships = context.ProjectMembers
            .Where(m => m.ProjectId == projectId && m.UserId == userId).Future();

        if (!(await projects.ToListAsync(token)).Any())
        {
            return ProjectSaveResult.NotFound;
        }

        var project = projects.ToList().Single();

        if (project.ProjectManagerId == userId)
        {
            return ProjectSaveResult.ManagerRequired;
        }

        var member = memberships.ToList().SingleOrDefault();

        if (member is null)
        {
            return ProjectSaveResult.NotAssigned;
        }
        context.ProjectMembers.Remove(member);
        return ProjectSaveResult.Saved;
    }
}
