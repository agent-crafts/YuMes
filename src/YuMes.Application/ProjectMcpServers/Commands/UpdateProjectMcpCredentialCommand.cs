using Mediator;
using YuMes.Application.ProjectMcpServers.Models;

namespace YuMes.Application.ProjectMcpServers.Commands;

public sealed record UpdateProjectMcpCredentialCommand(Guid ProjectId, Guid ServerId, bool IsOwner, string? BearerToken,
    string? Username, string? Password, string? ApiKeyHeader, string? ApiKey, DateOnly? ExpirationDate, bool Remove, bool IsValid)
    : ICommand<ProjectMcpOperationResult>
{
    public override string ToString() => nameof(UpdateProjectMcpCredentialCommand);
}

public sealed class UpdateProjectMcpCredentialHandler(ISender sender)
    : ICommandHandler<UpdateProjectMcpCredentialCommand, ProjectMcpOperationResult>
{
    public async ValueTask<ProjectMcpOperationResult> Handle(UpdateProjectMcpCredentialCommand command, CancellationToken token) =>
        command.Remove
            ? await sender.Send(new RemoveProjectMcpCredentialCommand(command.ProjectId, command.ServerId, command.IsOwner, command.IsValid), token)
            : await sender.Send(new SaveProjectMcpCredentialCommand(command.ProjectId, command.ServerId, command.IsOwner,
                command.BearerToken, command.Username, command.Password, command.ApiKeyHeader, command.ApiKey,
                command.ExpirationDate, command.IsValid), token);
}
