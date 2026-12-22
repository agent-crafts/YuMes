using Microsoft.AspNetCore.Http;
using System.Linq.Expressions;
using YuMes.Domain.Entities;
using YuMes.Domain.Enums;
using YuMes.Domain.Repositories;

namespace YuMes.IntegrationTests.Web;

internal sealed class TestProjects(IHttpContextAccessor accessor) : IProjectRepository
{
    internal static readonly Project SelectedProject = CreateTestProject();
    private static Project CreateTestProject()
    {
        var project = YuMes.Domain.Entities.Project.Create("Test project");
        typeof(Base).GetProperty(nameof(Base.Id))!.SetValue(project, Guid.Parse("11111111-1111-1111-1111-111111111111"));
        return project;
    }
    private static readonly ProjectSummary Project = new(SelectedProject.Id, SelectedProject.Name, null, null);
    public Task<IReadOnlyList<ProjectSummary>> ListAsync(CancellationToken token) => Task.FromResult<IReadOnlyList<ProjectSummary>>([Project]);
    public Task<IReadOnlyList<ProjectSummary>> ListAssignedAsync(Guid userId, CancellationToken token) => Task.FromResult<IReadOnlyList<ProjectSummary>>([Project with { ProjectManagerId = accessor.HttpContext?.User.IsInRole("ProjectManager") == true ? userId : null }]);
    public Task<Project?> GetByIdAsync(Guid id, CancellationToken token = default) => Task.FromResult<Project?>(id == SelectedProject.Id ? SelectedProject : null);
    public Task<Project?> SingleOrDefaultAsync(Expression<Func<Project, bool>> predicate, CancellationToken token = default) => throw new NotSupportedException();
    public Task<IReadOnlyList<Project>> ListAsync(int skip = 0, int take = 50, CancellationToken token = default) => throw new NotSupportedException();
    public void Add(Project entity) => throw new NotSupportedException();
    public void Update(Project entity) => throw new NotSupportedException();
    public void Remove(Project entity) => throw new NotSupportedException();
    public Task<ProjectSaveResult> CreateAsync(Project project, CancellationToken token) => throw new NotSupportedException();
    public Task<ProjectSaveResult> UpdateAsync(Guid id, string name, string? description, string? logoUrl, CancellationToken token) => throw new NotSupportedException();
    public Task<ProjectSaveResult> DeleteAsync(Guid id, CancellationToken token) => throw new NotSupportedException();
    public Task<IReadOnlyList<ProjectMemberSummary>> ListMembersAsync(Guid projectId, CancellationToken token) => throw new NotSupportedException();
    public Task<bool> IsAssignedAsync(Guid projectId, Guid userId, CancellationToken token) => Task.FromResult(projectId == Project.Id);
    public Task<bool> IsAnyManagerAsync(Guid userId, CancellationToken token) => Task.FromResult(false);
    public Task<bool> IsManagerAsync(Guid projectId, Guid userId, CancellationToken token) => Task.FromResult(projectId == Project.Id);
    public Task<ProjectSaveResult> SetMemberRoleAsync(Guid projectId, Guid userId, UserRole role, CancellationToken token) => throw new NotSupportedException();
    public Task<ProjectSaveResult> AssignMemberAsync(Guid projectId, Guid userId, UserRole role, CancellationToken token) => throw new NotSupportedException();
    public Task<ProjectSaveResult> RemoveMemberAsync(Guid projectId, Guid userId, CancellationToken token) => throw new NotSupportedException();
}
