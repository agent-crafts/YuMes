using YuMes.Domain.Entities;
using YuMes.Domain.Enums;
using YuMes.Domain.Repositories;

namespace YuMes.Application.McpServers.Models;

public sealed record McpToolSyncAvailability(bool CanSync, string? Reason = null, bool NeedsCredentialConfiguration = false)
{
    public static McpToolSyncAvailability Evaluate(McpServer server, Guid? selectedProjectId,
        Guid? activeProjectId, ProjectMcpServerItem? integration, bool isOwner)
    {
        if (!isOwner) return new(false, "Only workspace owners can sync tools.");
        if (server.AuthenticationType == McpAuthenticationType.None) return new(true);
        if (selectedProjectId is null)
            return new(false, "Select a workspace project and add credentials before syncing tools.");
        if (integration?.HasCredential != true)
            return new(false, "Add credentials in Configurations before syncing tools.", true);
        if (integration.ExpiresAtUtc is { } expiration && expiration <= DateTimeOffset.UtcNow)
            return new(false, "Update the expired credentials in Configurations before syncing tools.", true);
        // Stored MCP discovery resolves credentials from the active workspace project.
        // Never silently sync with another project's credentials.
        if (selectedProjectId != activeProjectId)
            return new(false, "Switch the active workspace project to this project before syncing tools.");
        return new(true);
    }
}
