using Mediator;

namespace YuMes.Application.Tools.Commands;

public sealed record ManageScopedToolCommand(Guid ToolId, ToolManagementAction Action, string? ConfirmationName,
    Guid? ProjectId, bool IsOwner, Guid? McpServerId = null) : ICommand<ToolManagementResult>;

public sealed class ManageScopedToolHandler(ISender sender) : ICommandHandler<ManageScopedToolCommand, ToolManagementResult>
{
    public async ValueTask<ToolManagementResult> Handle(ManageScopedToolCommand command, CancellationToken token)
    {
        if (command.Action == ToolManagementAction.Delete)
        {
            if (command.McpServerId.HasValue) return ToolManagementResult.Invalid;
            if (!command.IsOwner) return ToolManagementResult.Forbidden;
            return await sender.Send(new ManageToolCommand(command.ToolId, command.Action, command.ConfirmationName), token);
        }

        return ToolManagementResult.Invalid;
    }
}
