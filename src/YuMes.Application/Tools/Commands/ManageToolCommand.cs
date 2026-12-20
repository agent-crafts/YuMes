using Mediator;
using YuMes.Domain.Extensions;
using YuMes.Domain.Repositories;

namespace YuMes.Application.Tools.Commands;

public sealed record ManageToolCommand(Guid Id, ToolManagementAction Action, string? ConfirmationName) : ICommand<ToolManagementResult>;

public sealed class ManageToolHandler(IToolRepository repository, IUnitOfWork work) : ICommandHandler<ManageToolCommand, ToolManagementResult>
{
    public async ValueTask<ToolManagementResult> Handle(ManageToolCommand command, CancellationToken token)
    {
        var (id, action, confirmationName) = command;
        if (!Enum.IsDefined(action)) return ToolManagementResult.Invalid;
        return await work.ExecuteAsync(async ct =>
        {
            var tool = await repository.GetByIdAsync(id, ct);
            if (tool is null) return ToolManagementResult.NotFound;
            if (!string.Equals(tool.DisplayName, confirmationName, StringComparison.Ordinal))
                return ToolManagementResult.ConfirmationMismatch;
            switch (action)
            {
                case ToolManagementAction.Enable: tool.Enable(); break;
                case ToolManagementAction.Disable: tool.Disable(); break;
                case ToolManagementAction.Delete: tool.SoftDelete(); break;
            }
            return ToolManagementResult.Saved;
        }, ToolManagementResult.Saved, _ => ToolManagementResult.Conflict, token);
    }
}
