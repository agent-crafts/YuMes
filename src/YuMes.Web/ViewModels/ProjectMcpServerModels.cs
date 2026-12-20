using YuMes.Domain.Repositories;

namespace YuMes.Web.ViewModels;

public sealed record ProjectMcpServerListModel(Guid ProjectId, string ProjectName, IReadOnlyList<ProjectMcpServerItem> Items);
public sealed record ProjectMcpServerProfileModel(Guid ProjectId, string ProjectName, ProjectMcpServerItem Integration,
    bool Enabled, string Settings);
