using Mediator;
using YuMes.Domain.Enums;
using YuMes.Domain.Extensions;
using YuMes.Domain.Repositories;

namespace YuMes.Application.McpServers.Commands;

public sealed record RemoveMcpCredentialCommand(Guid ServerId) : ICommand<McpAuthenticationResult>;

public sealed class RemoveMcpCredentialHandler(IMcpServerRepository servers, IUnitOfWork unitOfWork)
    : ICommandHandler<RemoveMcpCredentialCommand, McpAuthenticationResult>
{
    public async ValueTask<McpAuthenticationResult> Handle(RemoveMcpCredentialCommand command, CancellationToken token) =>
        await unitOfWork.ExecuteAsync(async ct =>
        {
            var server = await servers.GetByIdAsync(command.ServerId, ct);
            if (server is null)
                return McpAuthenticationResult.ServerNotFound;

            if (server.AuthenticationType is not (McpAuthenticationType.BearerToken or McpAuthenticationType.Basic or McpAuthenticationType.ApiKey))
                return McpAuthenticationResult.InvalidSettings;

            server.RemoveCredential();

            return McpAuthenticationResult.Success;
        }, McpAuthenticationResult.Success, _ => McpAuthenticationResult.PersistenceConflict, token);
}
