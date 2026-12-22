using YuMes.Domain.Extensions;
using YuMes.Domain.Entities;
using YuMes.Domain.Repositories;

namespace YuMes.Application.TeamDirectory.Commands;

public sealed record CreateTeamMemberCommand(string Name, string Icon, 
    Guid AgentId, Guid DisciplineId, Guid? ReportsToId, string? Description, string? AdditionalInstructions);

public sealed class CreateTeamMemberHandler(ITeamDirectoryRepository directory, IUnitOfWork work)
{
    public Task<TeamMemberSaveResult> HandleAsync(CreateTeamMemberCommand command, CancellationToken token = default) =>
        work.ExecuteAsync(ct => directory.CreateAsync(TeamMember.Create(command.Name, command.Icon, 
            command.AgentId, command.DisciplineId, command.Description, command.AdditionalInstructions),
            command.ReportsToId, ct), TeamMemberSaveResult.Saved, _ => TeamMemberSaveResult.Conflict, token);
}
