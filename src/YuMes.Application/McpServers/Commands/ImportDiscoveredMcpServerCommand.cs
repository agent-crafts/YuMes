using Mediator;
using Microsoft.Extensions.Logging;
using YuMes.Application.McpServers.Models;
using YuMes.Application.Tools.Mcp.Commands;

namespace YuMes.Application.McpServers.Commands;

public sealed record ImportDiscoveredMcpServerCommand(string Name, string Endpoint, string[] Selected, McpRegistrationConnection? Connection)
    : ICommand<IntegrationManagementResult>
{
    public override string ToString() => nameof(ImportDiscoveredMcpServerCommand);
}

public sealed class ImportDiscoveredMcpServerHandler(ISender sender, ILogger<ImportDiscoveredMcpServerHandler> logger)
    : ICommandHandler<ImportDiscoveredMcpServerCommand, IntegrationManagementResult>
{
    public async ValueTask<IntegrationManagementResult> Handle(ImportDiscoveredMcpServerCommand command, CancellationToken token)
    {
        var connection = command.Connection;
        if (connection is null || string.IsNullOrWhiteSpace(command.Name) || string.IsNullOrWhiteSpace(command.Endpoint) ||
            connection.Name != command.Name || connection.Endpoint != command.Endpoint)
            return IntegrationManagementResult.Invalid;

        try
        {
            var imported = await sender.Send(new ImportMcpServerCommand(command.Name, command.Endpoint, command.Selected,
                connection.AuthenticationType, connection.Credentials.BearerToken, connection.ExpiresAtUtc)
                { Credential = connection.Credentials.Create(connection.AuthenticationType) }, token);
            return imported ? IntegrationManagementResult.Saved : IntegrationManagementResult.Failed;
        }
        catch (Exception ex) when (!token.IsCancellationRequested)
        {
            logger.LogWarning("MCP import failed: {ErrorType}", ex.GetType().Name);
            return IntegrationManagementResult.Failed;
        }
    }
}
