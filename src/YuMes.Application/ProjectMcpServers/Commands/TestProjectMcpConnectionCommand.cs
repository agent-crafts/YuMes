using Microsoft.Extensions.Logging;
using Mediator;
using YuMes.Application.ProjectMcpServers.Helpers;
using YuMes.Application.ProjectMcpServers.Models;
namespace YuMes.Application.ProjectMcpServers.Commands;

public sealed record TestProjectMcpConnectionCommand(Guid ProjectId, Guid ServerId, bool IsOwner) : ICommand<ProjectMcpOperationResult>;
public sealed class TestProjectMcpConnectionHandler(ProjectMcpAccess access, ProjectMcpServerCredentialHandler credentials, ISender sender, ILogger<TestProjectMcpConnectionHandler> logger)
    : ICommandHandler<TestProjectMcpConnectionCommand, ProjectMcpOperationResult>
{
    public async ValueTask<ProjectMcpOperationResult> Handle(TestProjectMcpConnectionCommand command, CancellationToken token)
    {
        if (await access.GetAsync(command.ProjectId, command.IsOwner, token) is null) return ProjectMcpOperationResult.Missing();
        try
        {
            var count = await credentials.TestAsync(command.ProjectId, command.ServerId, sender, token);
            return new(true, $"{count} tools discovered.");
        }
        catch (Exception ex) when (!token.IsCancellationRequested)
        {
            logger.LogWarning("Project MCP connection test failed: {ErrorType}", ex.GetType().Name);
            return new(false, ex is UnauthorizedAccessException
                ? "The project credential is unavailable, expired or unauthorized."
                : "Check the integration endpoint, project credentials and connectivity, then try again.");
        }
    }
}
