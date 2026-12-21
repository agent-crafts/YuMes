using Mediator;
using Microsoft.Extensions.Logging;
using YuMes.Application.Tools.Mcp.Commands;

namespace YuMes.Application.McpServers.Commands;

public sealed record ImportIntegrationToolsCommand(Guid ServerId, string[] Selected) : ICommand<bool>;

public sealed class ImportIntegrationToolsHandler(ISender sender, ILogger<ImportIntegrationToolsHandler> logger)
    : ICommandHandler<ImportIntegrationToolsCommand, bool>
{
    public async ValueTask<bool> Handle(ImportIntegrationToolsCommand command, CancellationToken token)
    {
        try
        {
            return await sender.Send(new AddMcpServerToolsCommand(command.ServerId, command.Selected), token);
        }
        catch (Exception ex) when (!token.IsCancellationRequested)
        {
            logger.LogWarning("MCP tool import failed: {ErrorType}", ex.GetType().Name);
            return false;
        }
    }
}
