using YuMes.Domain.Repositories;

namespace YuMes.Web.ViewModels.Teams;

public sealed record TeamDirectoryPage(TeamDirectoryResult Directory, bool CanManage);
public sealed record TeamMemberEditPage(Guid? Id, TeamMemberForm Form, TeamDirectoryResult Directory, IReadOnlyList<AgentSummary> Agents);
