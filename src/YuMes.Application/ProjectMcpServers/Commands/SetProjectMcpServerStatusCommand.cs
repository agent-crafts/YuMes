using Mediator;
using YuMes.Application.McpServers.Commands;
using YuMes.Application.ProjectMcpServers.Helpers;
using YuMes.Domain.Extensions;
using YuMes.Domain.Repositories;

namespace YuMes.Application.ProjectMcpServers.Commands;

public sealed record SetProjectMcpServerStatusCommand(Guid ProjectId, Guid ServerId, bool IsOwner, bool Enabled,
    string? ConfirmationName, bool IsValid) : ICommand<IntegrationManagementResult>;

public sealed class SetProjectMcpServerStatusHandler(ProjectMcpAccess access, IProjectMcpServerRepository integrations, IUnitOfWork work)
    : ICommandHandler<SetProjectMcpServerStatusCommand, IntegrationManagementResult>
{
    public async ValueTask<IntegrationManagementResult> Handle(SetProjectMcpServerStatusCommand command, CancellationToken token)
    {
        try
        {
            return await work.ExecuteAsync(async ct =>
            {
                if (await access.GetAsync(command.ProjectId, command.IsOwner, ct) is null) return IntegrationManagementResult.NotFound;
                var item = await integrations.GetAsync(command.ProjectId, command.ServerId, ct);
                if (item is null) return IntegrationManagementResult.NotFound;
                if (!string.Equals(item.Name, command.ConfirmationName, StringComparison.Ordinal))
                    return IntegrationManagementResult.Invalid;
                if (!command.IsValid) return IntegrationManagementResult.Failed;
                return await integrations.SetAsync(command.ProjectId, command.ServerId, command.Enabled, item.Settings, ct)
                    ? IntegrationManagementResult.Saved : IntegrationManagementResult.Failed;
            }, IntegrationManagementResult.Saved, _ => IntegrationManagementResult.Failed, token);
        }
        catch (ArgumentException) { return IntegrationManagementResult.Failed; }
    }
}
