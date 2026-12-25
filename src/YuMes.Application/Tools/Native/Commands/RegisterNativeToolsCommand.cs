using Mediator;
using YuMes.Domain.Entities;
using YuMes.Domain.Enums;
using YuMes.Domain.Extensions;
using YuMes.Domain.Repositories;

namespace YuMes.Application.Tools.Native.Commands;

public sealed record RegisterNativeToolsCommand(string[] Selected) : ICommand<bool>;

public sealed class RegisterNativeToolsHandler(NativeToolDefinitions definitions, IToolRepository tools, IUnitOfWork work, IProjectAgentToolRepository projectAgentTools) : ICommandHandler<RegisterNativeToolsCommand, bool>
{
    public async ValueTask<bool> Handle(RegisterNativeToolsCommand command, CancellationToken token)
    {
        var selected = command.Selected;
        if (selected.Length is 0 or > 100 || selected.Distinct(StringComparer.OrdinalIgnoreCase).Count() != selected.Length)
            return false;
        var available = definitions.List();
        var entries = new List<Tool>();
        foreach (var name in selected)
        {
            var matches = available.Where(d => string.Equals(d.Name, name, StringComparison.Ordinal)).ToArray();
            if (matches.Length != 1) return false;
            var d = matches[0];
            entries.Add(Tool.Create(d.Name, d.DisplayName, d.Description, ToolType.Native, d.InputSchema));
        }
        return await work.ExecuteAsync(async ct =>
        {
            var registrations = new List<(Tool Entry, Tool? Existing)>();
            foreach (var entry in entries)
            {
                var existing = await tools.GetNativeByNameIncludingDeletedAsync(entry.Name, ct);
                if (existing is not null && (existing.Type != ToolType.Native || existing.IsActive))
                    return false;
                registrations.Add((entry, existing));
            }
            foreach (var (entry, existing) in registrations)
            {
                if (existing is null) tools.Add(entry);
                else
                {
                    await projectAgentTools.RemoveForToolAsync(existing.Id, ct);
                    existing.RestoreNativeRegistration(entry.DisplayName, entry.Description, entry.InputSchema!);
                }
            }
            return true;
        }, true, _ => false, token);
    }
}
