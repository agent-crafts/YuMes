using Mediator;
using YuMes.Domain.Extensions;
using YuMes.Domain.Repositories;

namespace YuMes.Application.McpServers.Commands;

public sealed record DeleteMcpServerCommand(Guid ServerId) : ICommand<bool>;

public sealed class DeleteMcpServerHandler(
    IMcpServerRepository servers,
    IUnitOfWork unitOfWork) : ICommandHandler<DeleteMcpServerCommand, bool>
{
    public async ValueTask<bool> Handle(DeleteMcpServerCommand command, CancellationToken cancellationToken) =>
        await unitOfWork.ExecuteAsync(async ct =>
        {
            var server = await servers.GetByIdAsync(command.ServerId, ct);
            if (server is null)
                return false;

            server.SoftDelete();

            return true;
        }, true, _ => false, cancellationToken);
}
