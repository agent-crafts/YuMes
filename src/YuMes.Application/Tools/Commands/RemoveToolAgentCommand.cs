using Mediator;
using YuMes.Application.Agents.Helpers;
using YuMes.Domain.Extensions;
using YuMes.Domain.Repositories;
using YuMes.Domain.Services;

namespace YuMes.Application.Tools.Commands;

public sealed record RemoveToolAgentCommand(Guid ToolId, Guid AgentId, string? ConfirmationName) : ICommand<SetToolPermissionsResult>;

public sealed class RemoveToolAgentHandler(
    IToolRepository repository,
    IAgentRepository agents,
    IApplicationContext context,
    IUserRepository users,
    IUnitOfWork work)
    : ICommandHandler<RemoveToolAgentCommand, SetToolPermissionsResult>
{
    public async ValueTask<SetToolPermissionsResult> Handle(RemoveToolAgentCommand command, CancellationToken token)
    {
        return await work.ExecuteAsync(async ct =>
        {
            if (!await CatalogAgentAccess.IsOwnerAsync(context, users, ct) ||
                await agents.GetIdentityByIdAsync(command.AgentId, ct) is null)
            {
                return SetToolPermissionsResult.NotFound;
            }

            if (command.ToolId == Guid.Empty)
            {
                return SetToolPermissionsResult.Invalid;
            }

            var tool = await repository.GetByIdAsync(command.ToolId, ct);
            if (tool is null)
            {
                return SetToolPermissionsResult.NotFound;
            }

            if (!string.Equals(tool.DisplayName, command.ConfirmationName, StringComparison.Ordinal))
            {
                return SetToolPermissionsResult.Invalid;
            }

            tool.RevokePermission(command.AgentId);
            return SetToolPermissionsResult.Saved;
        }, SetToolPermissionsResult.Saved, _ => SetToolPermissionsResult.Conflict, token);
    }
}
