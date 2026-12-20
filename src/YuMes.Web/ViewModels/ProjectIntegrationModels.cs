using YuMes.Domain.Repositories;

namespace YuMes.Web.ViewModels;

public sealed record ProjectIntegrationListModel(Guid ProjectId, string ProjectName, IReadOnlyList<ProjectIntegrationItem> Items);
public sealed record ProjectIntegrationProfileModel(Guid ProjectId, string ProjectName, ProjectIntegrationItem Integration,
    bool Enabled, string Settings);
