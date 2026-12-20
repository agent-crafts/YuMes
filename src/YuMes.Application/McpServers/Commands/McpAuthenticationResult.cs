namespace YuMes.Application.McpServers.Commands;

public enum McpAuthenticationResult
{
    Success,
    ServerNotFound,
    InvalidSettings,
    ConnectionFailed,
    PersistenceConflict
}
