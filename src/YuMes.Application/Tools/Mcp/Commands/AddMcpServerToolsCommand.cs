using YuMes.Application.Tools.Mcp.Helpers;
using Mediator;
using YuMes.Application.Tools.Mcp.Queries;
using YuMes.Domain.Entities;
using YuMes.Domain.Extensions;
using YuMes.Domain.Repositories;

namespace YuMes.Application.Tools.Mcp.Commands;

public sealed record AddMcpServerToolsCommand(Guid ServerId, string[] Selected) : ICommand<bool>;

public sealed class AddMcpServerToolsHandler(
    DiscoverMcpServerToolsHandler discovery,
    IMcpServerRepository servers,
    IMcpToolRepository remoteTools,
    IToolRepository tools,
    IUnitOfWork unitOfWork) : ICommandHandler<AddMcpServerToolsCommand, bool>
{
    public async ValueTask<bool> Handle(AddMcpServerToolsCommand command, CancellationToken token)
    {
        if (!McpToolImport.IsValidSelection(command.Selected))
            return false;

        var server = await servers.GetByIdAsync(command.ServerId, token);
        if (server is null)
            return false;

        var endpoint = server.Endpoint;
        var discovered = await discovery.Handle(new DiscoverMcpServerToolsQuery(server), token);

        return await unitOfWork.ExecuteAsync(async ct =>
        {
            // Re-read inside the serializable transaction so discovery from an old
            // endpoint cannot be imported after an integration edit.
            if (!string.Equals(await servers.GetEndpointAsync(command.ServerId, ct), endpoint, StringComparison.Ordinal))
                return false;

            var existing = await remoteTools.ListByServerIdAsync(command.ServerId, ct);
            var entries = new List<(Tool Tool, McpTool Remote, McpTool? Previous)>();

            foreach (var name in command.Selected)
            {
                var descriptor = discovered.SingleOrDefault(candidate => candidate.Name == name);
                if (descriptor is null || !McpToolImport.IsValidName(name))
                    return false;

                var previous = existing.SingleOrDefault(candidate => candidate.RemoteName == name);
                if (previous is not null && await tools.GetByIdAsync(previous.ToolId, ct) is not null)
                    return false;

                var (tool, remote) = McpToolImport.CreateEntry(server, descriptor);
                entries.Add((tool, remote, previous));
            }

            foreach (var (tool, remote, previous) in entries)
            {
                if (previous is not null)
                    remoteTools.Remove(previous);

                tools.Add(tool);
                remoteTools.Add(remote);
            }

            return true;
        }, true, _ => false, token);
    }
}
