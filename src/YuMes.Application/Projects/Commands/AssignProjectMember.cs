using YuMes.Domain.Extensions;
using YuMes.Domain.Entities;
using YuMes.Domain.Enums;
using YuMes.Domain.Repositories;

namespace YuMes.Application.Projects.Commands;

public sealed record AssignProjectMemberCommand(Guid ProjectId, Guid UserId, UserRole Role = UserRole.User, bool UpdateRole = false);

public sealed class AssignProjectMemberHandler(IProjectRepository projects, IUnitOfWork work)
{
    public Task<ProjectSaveResult> HandleAsync(AssignProjectMemberCommand command, CancellationToken token = default) =>
        work.ExecuteAsync(ct => command.UpdateRole ? projects.SetMemberRoleAsync(command.ProjectId, command.UserId, command.Role, ct) : projects.AssignMemberAsync(command.ProjectId, command.UserId, command.Role, ct), ProjectSaveResult.Saved, failure => failure == PersistenceFailure.DuplicateProjectMembership ? ProjectSaveResult.AlreadyAssigned : ProjectSaveResult.Conflict, token);
}
