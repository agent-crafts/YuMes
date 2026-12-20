namespace YuMes.Application.ProjectMcpServers.Models;

public sealed record ProjectMcpOperationResult(bool Success, string Message, bool NotFound = false)
{
    public static ProjectMcpOperationResult Missing() => new(false, "", true);
}
