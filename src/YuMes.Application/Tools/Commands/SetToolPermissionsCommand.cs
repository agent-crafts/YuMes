using Mediator;
using YuMes.Domain.Extensions;
using YuMes.Domain.Repositories;

namespace YuMes.Application.Tools.Commands;

public enum SetToolPermissionsResult { Saved, NotFound, Invalid, Conflict }

public sealed record SetToolPermissionsCommand(Guid Id, IReadOnlyCollection<Guid> AgentIds) : ICommand<SetToolPermissionsResult>;

public sealed class SetToolPermissionsHandler(IToolRepository repository, IAgentRepository agents, IUnitOfWork work) : ICommandHandler<SetToolPermissionsCommand, SetToolPermissionsResult>
{
    public async ValueTask<SetToolPermissionsResult> Handle(SetToolPermissionsCommand command, CancellationToken token)
    {
        var (id, agentIds) = command;
        if (agentIds.Any(id => id == Guid.Empty)) return SetToolPermissionsResult.Invalid;
        return await work.ExecuteAsync(async ct =>
        {
            var tool = await repository.GetByIdAsync(id, ct);
            if (tool is null) return SetToolPermissionsResult.NotFound;
            if (!await agents.ExistAllAsync(agentIds, ct)) return SetToolPermissionsResult.Invalid;
            foreach (var agentId in tool.Permissions.Select(p => p.AgentId).Except(agentIds).ToArray()) tool.RevokePermission(agentId);
            foreach (var agentId in agentIds.Distinct()) tool.GrantPermission(agentId);
            return SetToolPermissionsResult.Saved;
        }, SetToolPermissionsResult.Saved, _ => SetToolPermissionsResult.Conflict, token);
    }
}
