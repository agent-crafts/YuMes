using Mediator;
using YuMes.Application.ProjectMcpServers.Helpers;
using YuMes.Application.ProjectMcpServers.Models;
namespace YuMes.Application.ProjectMcpServers.Commands;

public sealed record SaveProjectMcpServerCommand(Guid ProjectId, Guid ServerId, bool IsOwner, bool Enabled, string? Settings, bool IsValid) : ICommand<ProjectMcpOperationResult>;
public sealed class SaveProjectMcpServerHandler(ProjectMcpAccess access, ProjectMcpServerHandler integrations)
    : ICommandHandler<SaveProjectMcpServerCommand, ProjectMcpOperationResult>
{
    public async ValueTask<ProjectMcpOperationResult> Handle(SaveProjectMcpServerCommand command, CancellationToken token)
    {
        if (await access.GetAsync(command.ProjectId, command.IsOwner, token) is null ||
            await integrations.GetAsync(command.ProjectId, command.ServerId, token) is null) return ProjectMcpOperationResult.Missing();
        var result = command.IsValid
            ? await integrations.HandleAsync(new(command.ProjectId, command.ServerId, command.Enabled, command.Settings ?? ""), token)
            : ProjectMcpServerResult.Invalid;
        return result switch
        {
            ProjectMcpServerResult.Saved => new(true, "Integration configuration saved."),
            ProjectMcpServerResult.Unavailable => new(false, "This integration is unavailable."),
            ProjectMcpServerResult.Conflict => new(false, "The configuration changed. Reload and try again."),
            _ => new(false, "Enter a JSON object with unique names and string values within the size limit.")
        };
    }
}
