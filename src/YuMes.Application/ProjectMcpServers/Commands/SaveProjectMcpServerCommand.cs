using Mediator;
using YuMes.Application.ProjectMcpServers.Helpers;
using YuMes.Application.ProjectMcpServers.Models;
using YuMes.Domain.Extensions;
using YuMes.Domain.Repositories;

namespace YuMes.Application.ProjectMcpServers.Commands;

public sealed record SaveProjectMcpServerCommand(Guid ProjectId, Guid ServerId, bool IsOwner, bool Enabled, string? Settings, bool IsValid) : ICommand<ProjectMcpOperationResult>;

public sealed class SaveProjectMcpServerHandler(ProjectMcpAccess access, IProjectMcpServerRepository integrations, IUnitOfWork work)
    : ICommandHandler<SaveProjectMcpServerCommand, ProjectMcpOperationResult>
{
    public async ValueTask<ProjectMcpOperationResult> Handle(SaveProjectMcpServerCommand command, CancellationToken token)
    {
        if (await access.GetAsync(command.ProjectId, command.IsOwner, token) is null ||
            await integrations.GetAsync(command.ProjectId, command.ServerId, token) is null)
            return ProjectMcpOperationResult.Missing();
        var invalid = new ProjectMcpOperationResult(false, "Enter a JSON object with unique names and string values within the size limit.");
        if (!command.IsValid) return invalid;
        var saved = new ProjectMcpOperationResult(true, "Integration configuration saved.");
        try
        {
            return await work.ExecuteAsync(async ct =>
                await integrations.SetAsync(command.ProjectId, command.ServerId, command.Enabled, command.Settings ?? "", ct)
                    ? saved : new ProjectMcpOperationResult(false, "This integration is unavailable."),
                saved, _ => new ProjectMcpOperationResult(false, "The configuration changed. Reload and try again."), token);
        }
        catch (ArgumentException) { return invalid; }
    }
}
