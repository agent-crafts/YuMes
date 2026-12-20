using YuMes.Domain.Repositories;

namespace YuMes.Web.ViewModels;

public sealed record TeamDirectoryMemberCard(TeamMemberSummary Member, string DepartmentName, string ManagerName, bool CanManage);
public sealed record TeamDirectoryBranch(TeamDirectoryMemberCard Card, IReadOnlyList<TeamDirectoryBranch> Children);
