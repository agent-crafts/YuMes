using Mediator;
using YuMes.Domain.Extensions;
using YuMes.Domain.Repositories;

namespace YuMes.Application.Tools.Commands;

public sealed record RemoveToolAgentCommand(Guid ToolId, Guid AgentId, string? ConfirmationName) : ICommand<SetToolPermissionsResult>;

public sealed class RemoveToolAgentHandler(IToolRepository repository, IUnitOfWork work)
    : ICommandHandler<RemoveToolAgentCommand, SetToolPermissionsResult>
{
    public async ValueTask<SetToolPermissionsResult> Handle(RemoveToolAgentCommand command, CancellationToken token)
    {
        if (command.AgentId == Guid.Empty || command.ToolId == Guid.Empty) return SetToolPermissionsResult.Invalid;
        return await work.ExecuteAsync(async ct =>
        {
            var tool = await repository.GetByIdAsync(command.ToolId, ct);
            if (tool is null) return SetToolPermissionsResult.NotFound;
            if (!string.Equals(tool.DisplayName, command.ConfirmationName, StringComparison.Ordinal))
                return SetToolPermissionsResult.Invalid;
            tool.RevokePermission(command.AgentId);
            return SetToolPermissionsResult.Saved;
        }, SetToolPermissionsResult.Saved, _ => SetToolPermissionsResult.Conflict, token);
    }
}
