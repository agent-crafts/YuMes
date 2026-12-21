using Mediator;
using YuMes.Application.Tools.Commands;
using YuMes.Domain.Extensions;
using YuMes.Domain.Repositories;

namespace YuMes.Application.Agents.Commands;

public sealed record AssignAgentToolsCommand(Guid AgentId, IReadOnlyCollection<Guid> ToolIds) : ICommand<SetToolPermissionsResult>;

public sealed class AssignAgentToolsHandler(IToolRepository tools, IAgentRepository agents, IUnitOfWork work)
    : ICommandHandler<AssignAgentToolsCommand, SetToolPermissionsResult>
{
    public async ValueTask<SetToolPermissionsResult> Handle(AssignAgentToolsCommand command, CancellationToken token)
    {
        if (command.AgentId == Guid.Empty || command.ToolIds.Count == 0 || command.ToolIds.Any(id => id == Guid.Empty))
            return SetToolPermissionsResult.Invalid;
        return await work.ExecuteAsync(async ct =>
        {
            if (!await agents.ExistAllAsync(new[] { command.AgentId }, ct)) return SetToolPermissionsResult.NotFound;
            var selected = new List<YuMes.Domain.Entities.Tool>();
            foreach (var id in command.ToolIds.Distinct())
            {
                var tool = await tools.GetByIdAsync(id, ct);
                if (tool is null || !tool.IsActive) return SetToolPermissionsResult.Invalid;
                selected.Add(tool);
            }
            foreach (var tool in selected) tool.GrantPermission(command.AgentId);
            return SetToolPermissionsResult.Saved;
        }, SetToolPermissionsResult.Saved, _ => SetToolPermissionsResult.Conflict, token);
    }
}
