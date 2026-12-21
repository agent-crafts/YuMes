using Mediator;
using Microsoft.Extensions.Logging;
using YuMes.Application.McpServers.Models;
using YuMes.Application.McpServers.Queries;
using YuMes.Application.ProjectMcpServers.Commands;
using YuMes.Application.ProjectMcpServers.Helpers;
using YuMes.Application.ProjectMcpServers.Models;
using YuMes.Application.Tools.Mcp.Queries;
using YuMes.Domain.Services;

namespace YuMes.Application.McpServers.Commands;

public sealed record TestIntegrationConnectionCommand(Guid ServerId, Guid? ProjectId, bool IsOwner, bool Temporary, McpCredentialInput Credentials)
    : ICommand<IntegrationConnectionResult>
{
    public override string ToString() => nameof(TestIntegrationConnectionCommand);
}

public sealed record IntegrationConnectionResult(Guid? ProjectId, ProjectMcpOperationResult Result, bool ProjectTest = false);

public sealed class TestIntegrationConnectionHandler(ISender sender, IApplicationContext application, ProjectMcpAccess access,
    ILogger<TestIntegrationConnectionHandler> logger)
    : ICommandHandler<TestIntegrationConnectionCommand, IntegrationConnectionResult>
{
    public async ValueTask<IntegrationConnectionResult> Handle(TestIntegrationConnectionCommand command, CancellationToken token)
    {
        var projectId = command.ProjectId;
        var server = await sender.Send(new GetMcpServerQuery(command.ServerId), token);
        if (server is null) return new(projectId, ProjectMcpOperationResult.Missing());

        if (!command.IsOwner)
        {
            projectId ??= application.ProjectId;
            if (projectId is not Guid project || await access.GetAsync(project, false, token) is null)
                return new(projectId, ProjectMcpOperationResult.Missing());
            if (!command.Temporary)
                return new(projectId, await sender.Send(new TestProjectMcpConnectionCommand(project, command.ServerId, false), token), true);
        }

        try
        {
            var discovered = command.Temporary
                ? await sender.Send(new DiscoverMcpToolsQuery(server.Endpoint, server.AuthenticationType, command.Credentials.BearerToken, null)
                    { Credential = command.Credentials.Create(server.AuthenticationType) }, token)
                : await sender.Send(new DiscoverMcpServerToolsQuery(server), token);
            return new(projectId, new(true, $"{discovered.Count} tools discovered."));
        }
        catch (Exception ex) when (!token.IsCancellationRequested)
        {
            logger.LogWarning("MCP connection test failed: {ErrorType}", ex.GetType().Name);
            return new(projectId, new(false, ex is UnauthorizedAccessException
                ? "The stored credential is unavailable, expired or unauthorized. Check the authentication settings."
                : "Check the integration endpoint, authentication settings and connectivity, then try again."));
        }
    }
}
