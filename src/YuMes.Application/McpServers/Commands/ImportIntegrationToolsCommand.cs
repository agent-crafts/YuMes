using Mediator;
using Microsoft.Extensions.Logging;
using YuMes.Application.McpServers.Queries;
using YuMes.Application.Tools.Mcp.Commands;

namespace YuMes.Application.McpServers.Commands;

public sealed record ImportIntegrationToolsCommand(Guid ServerId, string[] Selected, Guid? ProjectId, bool IsOwner) : ICommand<bool>;

public sealed class ImportIntegrationToolsHandler(ISender sender, ILogger<ImportIntegrationToolsHandler> logger)
    : ICommandHandler<ImportIntegrationToolsCommand, bool>
{
    public async ValueTask<bool> Handle(ImportIntegrationToolsCommand command, CancellationToken token)
    {
        try
        {
            var profile = await sender.Send(new GetIntegrationProfileQuery(command.ServerId, command.ProjectId, command.IsOwner), token);
            if (profile?.SyncAvailability.CanSync != true) return false;
            return await sender.Send(new AddMcpServerToolsCommand(command.ServerId, command.Selected), token);
        }
        catch (Exception ex) when (!token.IsCancellationRequested)
        {
            logger.LogWarning("MCP tool import failed: {ErrorType}", ex.GetType().Name);
            return false;
        }
    }
}
