using Mediator;
using YuMes.Domain.Extensions;
using YuMes.Domain.Repositories;

namespace YuMes.Application.McpServers.Commands;

public sealed record SetMcpServerStatusCommand(Guid ServerId, bool Enabled) : ICommand<bool>;

public sealed class SetMcpServerStatusHandler(
    IMcpServerRepository servers,
    IUnitOfWork unitOfWork) : ICommandHandler<SetMcpServerStatusCommand, bool>
{
    public async ValueTask<bool> Handle(SetMcpServerStatusCommand command, CancellationToken cancellationToken) =>
        await unitOfWork.ExecuteAsync(async ct =>
        {
            var server = await servers.GetByIdAsync(command.ServerId, ct);
            if (server is null)
                return false;

            if (command.Enabled)
                server.Enable();
            else
                server.Disable();

            return true;
        }, true, _ => false, cancellationToken);
}
