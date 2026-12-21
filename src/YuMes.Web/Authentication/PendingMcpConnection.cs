using YuMes.Domain.Enums;
using YuMes.Application.McpServers.Models;
using YuMes.Agentic.Mcp.Authentication;

namespace YuMes.Web.Authentication;

public sealed record PendingMcpConnection(
    string Name,
    string Endpoint,
    McpAuthenticationType AuthenticationType,
    string? BearerToken,
    DateTimeOffset? ExpiresAtUtc)
{
    public string? Username { get; init; }
    public string? Password { get; init; }
    public string? ApiKeyHeader { get; init; }
    public string? ApiKey { get; init; }

    public McpRegistrationConnection ToApplicationConnection() => new(Name, Endpoint, AuthenticationType,
        new McpCredentialInput(BearerToken, Username, Password, ApiKeyHeader, ApiKey), ExpiresAtUtc);

    public static PendingMcpConnection FromApplicationConnection(McpRegistrationConnection connection) =>
        new(connection.Name, connection.Endpoint, connection.AuthenticationType, connection.Credentials.BearerToken, connection.ExpiresAtUtc)
        {
            Username = connection.Credentials.Username,
            Password = connection.Credentials.Password,
            ApiKeyHeader = connection.Credentials.ApiKeyHeader,
            ApiKey = connection.Credentials.ApiKey
        };

    public McpCredential? CreateCredential() => ToApplicationConnection().Credentials.Create(AuthenticationType);

    public override string ToString() => nameof(PendingMcpConnection);
}
