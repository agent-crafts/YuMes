using YuMes.Domain.Extensions;
using YuMes.Domain.Repositories;

namespace YuMes.Application.ProjectMcpServers;

public sealed record SetProjectMcpServerCommand(Guid ProjectId, Guid ServerId, bool Enabled, string Settings);

public enum ProjectMcpServerResult { Saved, Unavailable, Invalid, Conflict }

public sealed class ProjectMcpServerHandler(IProjectMcpServerRepository integrations, IUnitOfWork work)
{
    public Task<IReadOnlyList<ProjectMcpServerItem>> ListAsync(Guid projectId, CancellationToken token) =>
        integrations.ListAsync(projectId, token);

    public Task<ProjectMcpServerItem?> GetAsync(Guid projectId, Guid serverId, CancellationToken token) =>
        integrations.GetAsync(projectId, serverId, token);

    public async Task<ProjectMcpServerResult> HandleAsync(SetProjectMcpServerCommand command, CancellationToken token)
    {
        try
        {
            return await work.ExecuteAsync(async ct =>
                await integrations.SetAsync(command.ProjectId, command.ServerId, command.Enabled, command.Settings, ct)
                    ? ProjectMcpServerResult.Saved : ProjectMcpServerResult.Unavailable,
                ProjectMcpServerResult.Saved, _ => ProjectMcpServerResult.Conflict, token);
        }
        catch (ArgumentException) { return ProjectMcpServerResult.Invalid; }
    }
}
