using Mediator;
using YuMes.Domain.Extensions;
using YuMes.Domain.Repositories;

namespace YuMes.Application.Tools.Commands;

public sealed record ManageToolCommand(Guid Id, ToolManagementAction Action, string? ConfirmationName) : ICommand<ToolManagementResult>
{
    public Guid? McpServerId { get; init; }
}

public sealed class ManageToolHandler(IToolRepository repository, IUnitOfWork work, IMcpToolRepository remoteTools) : ICommandHandler<ManageToolCommand, ToolManagementResult>
{
    public async ValueTask<ToolManagementResult> Handle(ManageToolCommand command, CancellationToken token)
    {
        var (id, action, confirmationName) = command;
        if (action != ToolManagementAction.Delete) return ToolManagementResult.Invalid;
        return await work.ExecuteAsync(async ct =>
        {
            if (command.McpServerId is Guid serverId)
            {
                var remote = await remoteTools.GetByToolIdAsync(id, ct);
                if (remote is null || remote.McpServerId != serverId)
                    return ToolManagementResult.NotFound;
            }
            var tool = await repository.GetByIdAsync(id, ct);
            if (tool is null) return ToolManagementResult.NotFound;
            if (!string.Equals(tool.DisplayName, confirmationName, StringComparison.Ordinal))
                return ToolManagementResult.ConfirmationMismatch;
            tool.SoftDelete();
            return ToolManagementResult.Saved;
        }, ToolManagementResult.Saved, _ => ToolManagementResult.Conflict, token);
    }
}
