using YuMes.Domain.Enums;

namespace YuMes.Domain.Repositories;

public sealed record ProjectMcpServerCredential(
    string Endpoint,
    McpAuthenticationType AuthenticationType,
    string? ProtectedCredential,
    DateTimeOffset? ExpiresAtUtc);
