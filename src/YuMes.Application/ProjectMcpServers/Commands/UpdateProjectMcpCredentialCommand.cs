using YuMes.Agentic.Mcp.Authentication;
using YuMes.Domain.Enums;
using Mediator;
using YuMes.Application.ProjectMcpServers.Helpers;
using YuMes.Application.ProjectMcpServers.Models;
namespace YuMes.Application.ProjectMcpServers.Commands;

public sealed record UpdateProjectMcpCredentialCommand(Guid ProjectId, Guid ServerId, bool IsOwner, string? BearerToken,
    string? Username, string? Password, string? ApiKeyHeader, string? ApiKey, DateOnly? ExpirationDate, bool Remove, bool IsValid) : ICommand<ProjectMcpOperationResult>
{
    public override string ToString() => nameof(UpdateProjectMcpCredentialCommand);
}
public sealed class UpdateProjectMcpCredentialHandler(ProjectMcpAccess access, ProjectMcpServerHandler integrations, ProjectMcpServerCredentialHandler credentials)
    : ICommandHandler<UpdateProjectMcpCredentialCommand, ProjectMcpOperationResult>
{
    public async ValueTask<ProjectMcpOperationResult> Handle(UpdateProjectMcpCredentialCommand command, CancellationToken token)
    {
        if (await access.GetAsync(command.ProjectId, command.IsOwner, token) is null) return ProjectMcpOperationResult.Missing();
        var item = await integrations.GetAsync(command.ProjectId, command.ServerId, token);
        if (item is null) return ProjectMcpOperationResult.Missing();
        McpCredential? credential = item.AuthenticationType switch
        {
            McpAuthenticationType.BearerToken when command.BearerToken is not null => new BearerCredential(command.BearerToken),
            McpAuthenticationType.Basic when command.Username is not null && command.Password is not null => new BasicCredential(command.Username, command.Password),
            McpAuthenticationType.ApiKey when command.ApiKeyHeader is not null && command.ApiKey is not null => new ApiKeyCredential(command.ApiKeyHeader, command.ApiKey),
            _ => null
        };
        DateTimeOffset? expiration = command.ExpirationDate is { } date ? new DateTimeOffset(date.ToDateTime(TimeOnly.MaxValue), TimeSpan.Zero) : null;
        var saved = command.IsValid && (command.Remove
            ? await credentials.RemoveAsync(command.ProjectId, command.ServerId, token)
            : credential is not null && await credentials.SaveAsync(command.ProjectId, command.ServerId, credential, expiration, token));
        return new(saved, saved ? (command.Remove ? "Credential removed." : item.HasCredential ? "Credential updated." : "Credential saved.") :
            "Unable to update credentials. Save the project configuration first and check the authentication settings.");
    }
}
