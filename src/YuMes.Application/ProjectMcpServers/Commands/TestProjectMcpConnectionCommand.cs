using YuMes.Application.McpServers;
using YuMes.Application.Tools.Mcp.Queries;
using YuMes.Domain.Enums;
using YuMes.Domain.Repositories;
using YuMes.Domain.Services;
using Microsoft.Extensions.Logging;
using Mediator;
using YuMes.Application.ProjectMcpServers.Helpers;
using YuMes.Application.ProjectMcpServers.Models;
namespace YuMes.Application.ProjectMcpServers.Commands;

public sealed record TestProjectMcpConnectionCommand(Guid ProjectId, Guid ServerId, bool IsOwner) : ICommand<ProjectMcpOperationResult>;
public sealed class TestProjectMcpConnectionHandler(ProjectMcpAccess access, IProjectMcpServerRepository projects, IMcpServerRepository servers, ISecretProtector protector, ISender sender, ILogger<TestProjectMcpConnectionHandler> logger)
    : ICommandHandler<TestProjectMcpConnectionCommand, ProjectMcpOperationResult>
{
    public async ValueTask<ProjectMcpOperationResult> Handle(TestProjectMcpConnectionCommand command, CancellationToken token)
    {
        if (await access.GetAsync(command.ProjectId, command.IsOwner, token) is null) return ProjectMcpOperationResult.Missing();
        try
        {
            var item = await projects.GetAsync(command.ProjectId, command.ServerId, token);
            var server = await servers.GetByIdAsync(command.ServerId, token);
            if (item is null || !item.IsEnabled || !item.HasCredential || server is null || !server.IsActive ||
                server.AuthenticationType == McpAuthenticationType.None)
                throw new UnauthorizedAccessException("Project credential is unavailable.");
            var credential = await StoredMcpCredentialProvider.ReadAsync(projects, protector, command.ProjectId, command.ServerId,
                new Uri(server.Endpoint), token);
            var tools = await sender.Send(new DiscoverMcpToolsQuery(server.Endpoint, server.AuthenticationType, null,
                item.ExpiresAtUtc) { Credential = credential }, token);
            var count = tools.Count;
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
