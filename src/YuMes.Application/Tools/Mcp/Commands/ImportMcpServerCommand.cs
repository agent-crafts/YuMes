using YuMes.Application.McpServers.Helpers;
using YuMes.Application.Tools.Mcp.Helpers;
using Mediator;
using YuMes.Agentic.Mcp;
using YuMes.Agentic.Mcp.Authentication;
using YuMes.Application.Tools.Mcp.Queries;
using YuMes.Domain.Entities;
using YuMes.Domain.Enums;
using YuMes.Domain.Extensions;
using YuMes.Domain.Repositories;
using YuMes.Domain.Services;

namespace YuMes.Application.Tools.Mcp.Commands;

public sealed record ImportMcpServerCommand(
    string Name,
    string Endpoint,
    string[] Selected,
    McpAuthenticationType AuthenticationType,
    string? BearerToken,
    DateTimeOffset? ExpiresAtUtc) : ICommand<bool>
{
    public McpCredential? Credential { get; init; }

    public override string ToString() => nameof(ImportMcpServerCommand);
}

public sealed class ImportMcpServerHandler(
    DiscoverMcpToolsHandler discovery,
    IMcpServerRepository servers,
    IMcpToolRepository remoteTools,
    IToolRepository tools,
    IUnitOfWork unitOfWork) : ICommandHandler<ImportMcpServerCommand, bool>
{
    public async ValueTask<bool> Handle(ImportMcpServerCommand command, CancellationToken token)
    {
        var (name, endpoint, selected, authenticationType, bearerToken, expiresAtUtc) = command;

        if (!McpToolImport.IsValidSelection(selected))
            return false;

        if (!Uri.TryCreate(endpoint, UriKind.Absolute, out var parsedEndpoint))
            return false;

        McpConnectionOptions connection;
        try
        {
            connection = new McpConnectionOptions(parsedEndpoint);
        }
        catch (ArgumentException)
        {
            return false;
        }

        var server = McpServer.Create(name, connection.Endpoint.AbsoluteUri, authenticationType);
        var discovered = await discovery.Handle(
            new DiscoverMcpToolsQuery(server.Endpoint, authenticationType, bearerToken, expiresAtUtc)
            {
                Credential = command.Credential
            },
            token);

        var entries = new List<(Tool Tool, McpTool Remote)>();

        foreach (var remoteName in selected)
        {
            var descriptor = discovered.SingleOrDefault(tool => tool.Name == remoteName);
            if (descriptor is null || !McpToolImport.IsValidName(remoteName))
                return false;

            entries.Add(McpToolImport.CreateEntry(server, descriptor));
        }

        return await unitOfWork.ExecuteAsync(async ct =>
        {
            if (await servers.SingleOrDefaultAsync(candidate => candidate.Endpoint == server.Endpoint, ct) is not null)
                return false;

            servers.Add(server);

            foreach (var (tool, remote) in entries)
            {
                tools.Add(tool);
                remoteTools.Add(remote);
            }

            return true;
        }, true, _ => false, token);
    }
}
