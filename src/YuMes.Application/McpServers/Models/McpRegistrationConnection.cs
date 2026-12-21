using YuMes.Agentic.Mcp.Authentication;
using YuMes.Domain.Enums;

namespace YuMes.Application.McpServers.Models;

public sealed record McpCredentialInput(string? BearerToken, string? Username, string? Password, string? ApiKeyHeader, string? ApiKey)
{
    public McpCredential? Create(McpAuthenticationType authenticationType) => authenticationType switch
    {
        McpAuthenticationType.BearerToken when BearerToken is not null => new BearerCredential(BearerToken),
        McpAuthenticationType.Basic when Username is not null && Password is not null => new BasicCredential(Username, Password),
        McpAuthenticationType.ApiKey when ApiKeyHeader is not null && ApiKey is not null => new ApiKeyCredential(ApiKeyHeader, ApiKey),
        _ => null
    };

    public override string ToString() => nameof(McpCredentialInput);
}

public sealed record McpRegistrationConnection(string Name, string Endpoint, McpAuthenticationType AuthenticationType,
    McpCredentialInput Credentials, DateTimeOffset? ExpiresAtUtc)
{
    public override string ToString() => nameof(McpRegistrationConnection);
}
