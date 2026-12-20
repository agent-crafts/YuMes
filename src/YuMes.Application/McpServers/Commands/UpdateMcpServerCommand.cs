using Mediator;
using YuMes.Agentic.Mcp;
using YuMes.Domain.Catalogs;
using YuMes.Domain.Entities;
using YuMes.Domain.Enums;
using YuMes.Domain.Extensions;
using YuMes.Domain.Repositories;

namespace YuMes.Application.McpServers.Commands;

public sealed record UpdateMcpServerCommand(Guid ServerId, string Name, string Endpoint,
    McpAuthenticationType AuthenticationType, string Icon) : ICommand<UpdateMcpServerResult>;

public enum UpdateMcpServerResult { Success, ServerNotFound, InvalidSettings, DuplicateEndpoint, EndpointInUse, PersistenceConflict }

public sealed class UpdateMcpServerHandler(IMcpServerRepository servers, IMcpToolRepository tools, IProjectMcpServerRepository projectServers, IUnitOfWork unitOfWork)
    : ICommandHandler<UpdateMcpServerCommand, UpdateMcpServerResult>
{
    public async ValueTask<UpdateMcpServerResult> Handle(UpdateMcpServerCommand command, CancellationToken token)
    {
        if (!McpServerIcons.IsBrand(command.Icon) || string.IsNullOrWhiteSpace(command.Endpoint) ||
            command.Endpoint.Length > McpServer.EndpointLimit ||
            !Uri.TryCreate(command.Endpoint, UriKind.Absolute, out var endpoint))
            return UpdateMcpServerResult.InvalidSettings;

        string normalizedEndpoint;
        try
        {
            normalizedEndpoint = new McpConnectionOptions(endpoint).Endpoint.AbsoluteUri;
        }
        catch (ArgumentException)
        {
            return UpdateMcpServerResult.InvalidSettings;
        }

        return await unitOfWork.ExecuteAsync(async ct =>
        {
            var server = await servers.GetByIdAsync(command.ServerId, ct);
            if (server is null)
                return UpdateMcpServerResult.ServerNotFound;

            if (!string.Equals(new Uri(server.Endpoint).AbsoluteUri, normalizedEndpoint, StringComparison.Ordinal))
            {
                // Do not redirect existing tool permissions to a different remote endpoint.
                if ((await tools.ListCatalogByServerIdAsync(server.Id, ct)).Count != 0)
                    return UpdateMcpServerResult.EndpointInUse;

                if (await servers.SingleOrDefaultAsync(candidate => candidate.Id != server.Id &&
                    candidate.Endpoint == normalizedEndpoint, ct) is not null)
                    return UpdateMcpServerResult.DuplicateEndpoint;
            }

            var connectionChanged = new Uri(server.Endpoint).AbsoluteUri != normalizedEndpoint ||
                server.AuthenticationType != command.AuthenticationType;
            try
            {
                server.UpdateSettings(command.Name, normalizedEndpoint, command.AuthenticationType, command.Icon);
            }
            catch (ArgumentException)
            {
                return UpdateMcpServerResult.InvalidSettings;
            }

            if (connectionChanged)
                await projectServers.ClearCredentialsAsync(server.Id, ct);

            return UpdateMcpServerResult.Success;
        }, UpdateMcpServerResult.Success, _ => UpdateMcpServerResult.PersistenceConflict, token);
    }
}
