using Mediator;
using YuMes.Application.ProjectMcpServers.Helpers;
using YuMes.Application.ProjectMcpServers.Models;
using YuMes.Domain.Extensions;
using YuMes.Domain.Repositories;

namespace YuMes.Application.ProjectMcpServers.Commands;

public sealed record RemoveProjectMcpCredentialCommand(Guid ProjectId, Guid ServerId, bool IsOwner, bool IsValid) : ICommand<ProjectMcpOperationResult>;

public sealed class RemoveProjectMcpCredentialHandler(ProjectMcpAccess access, IProjectMcpServerRepository projects, IUnitOfWork work)
    : ICommandHandler<RemoveProjectMcpCredentialCommand, ProjectMcpOperationResult>
{
    public async ValueTask<ProjectMcpOperationResult> Handle(RemoveProjectMcpCredentialCommand command, CancellationToken token)
    {
        if (await access.GetAsync(command.ProjectId, command.IsOwner, token) is null ||
            await projects.GetAsync(command.ProjectId, command.ServerId, token) is null)
            return ProjectMcpOperationResult.Missing();
        var saved = command.IsValid && await work.ExecuteAsync(async ct =>
        {
            var config = await projects.GetTrackedAsync(command.ProjectId, command.ServerId, ct);
            if (config is null) return false;
            config.RemoveCredential();
            return true;
        }, true, _ => false, token);
        return new(saved, saved ? "Credential removed." :
            "Unable to update credentials. Save the project configuration first and check the authentication settings.");
    }
}
