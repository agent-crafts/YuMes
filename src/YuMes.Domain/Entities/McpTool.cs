using YuMes.Domain.Enums;

namespace YuMes.Domain.Entities;

public sealed class McpTool : Base
{
    public const int RemoteNameLimit = 256;

    private McpTool(Guid toolId, Guid mcpServerId, string remoteName)
    {
        if (toolId == Guid.Empty) throw new ArgumentException("Invalid tool ID.", nameof(toolId));
        if (mcpServerId == Guid.Empty) throw new ArgumentException("Invalid server ID.", nameof(mcpServerId));
        ArgumentException.ThrowIfNullOrWhiteSpace(remoteName);
        if (remoteName.Length > RemoteNameLimit || remoteName.Any(char.IsControl))
            throw new ArgumentException("Invalid remote tool name.", nameof(remoteName));
        ToolId = toolId;
        McpServerId = mcpServerId;
        RemoteName = remoteName;
    }

    public Guid ToolId { get; private set; }
    public Guid McpServerId { get; private set; }
    public string RemoteName { get; private set; }

    public static McpTool Create(Tool tool, McpServer server, string remoteName)
    {
        ArgumentNullException.ThrowIfNull(tool);
        ArgumentNullException.ThrowIfNull(server);
        if (tool.Type != ToolType.Mcp || !tool.IsActive)
            throw new ArgumentException("A non-deleted MCP tool is required.", nameof(tool));
        return new(tool.Id, server.Id, remoteName);
    }
}
