using YuMes.Domain.Extensions;
using YuMes.Domain.Repositories;

namespace YuMes.Application.ProjectIntegrations;

public sealed record SetProjectIntegrationCommand(Guid ProjectId, Guid ServerId, bool Enabled, string Settings);

public enum ProjectIntegrationResult { Saved, Unavailable, Invalid, Conflict }

public sealed class ProjectIntegrationHandler(IProjectIntegrationRepository integrations, IUnitOfWork work)
{
    public Task<IReadOnlyList<ProjectIntegrationItem>> ListAsync(Guid projectId, CancellationToken token) =>
        integrations.ListAsync(projectId, token);

    public Task<ProjectIntegrationItem?> GetAsync(Guid projectId, Guid serverId, CancellationToken token) =>
        integrations.GetAsync(projectId, serverId, token);

    public async Task<ProjectIntegrationResult> HandleAsync(SetProjectIntegrationCommand command, CancellationToken token)
    {
        try
        {
            return await work.ExecuteAsync(async ct =>
                await integrations.SetAsync(command.ProjectId, command.ServerId, command.Enabled, command.Settings, ct)
                    ? ProjectIntegrationResult.Saved : ProjectIntegrationResult.Unavailable,
                ProjectIntegrationResult.Saved, _ => ProjectIntegrationResult.Conflict, token);
        }
        catch (ArgumentException) { return ProjectIntegrationResult.Invalid; }
    }
}
