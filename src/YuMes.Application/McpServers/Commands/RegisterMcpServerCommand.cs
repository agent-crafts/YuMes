using Mediator;
using YuMes.Agentic.Mcp;
using YuMes.Domain.Catalogs;
using YuMes.Domain.Entities;
using YuMes.Domain.Enums;
using YuMes.Domain.Extensions;
using YuMes.Domain.Repositories;

namespace YuMes.Application.McpServers.Commands;

public sealed record RegisterMcpServerCommand(
    string Name, string Endpoint, McpAuthenticationType AuthenticationType, string Icon) : ICommand<Guid?>;

public sealed class RegisterMcpServerHandler(IMcpServerRepository servers, IUnitOfWork unitOfWork)
    : ICommandHandler<RegisterMcpServerCommand, Guid?>
{
    public async ValueTask<Guid?> Handle(RegisterMcpServerCommand command, CancellationToken token)
    {
        if (string.IsNullOrWhiteSpace(command.Name) || command.Name.Length > McpServer.NameLimit ||
            !McpServerIcons.IsBrand(command.Icon) || string.IsNullOrWhiteSpace(command.Endpoint) || command.Endpoint.Length > McpServer.EndpointLimit ||
            !Uri.TryCreate(command.Endpoint, UriKind.Absolute, out var endpoint))
            return null;

        McpServer server;
        try
        {
            // Validate connection options without opening a connection or resolving DNS.
            var connection = new McpConnectionOptions(endpoint);
            server = McpServer.Create(command.Name, connection.Endpoint.AbsoluteUri, command.AuthenticationType, command.Icon);
        }
        catch (ArgumentException)
        {
            return null;
        }

        return await unitOfWork.ExecuteAsync<Guid?>(async ct =>
        {
            if (await servers.SingleOrDefaultAsync(candidate => candidate.Endpoint == server.Endpoint, ct) is not null)
                return null;

            servers.Add(server);
            return server.Id;
        }, server.Id, _ => null, token);
    }
}
