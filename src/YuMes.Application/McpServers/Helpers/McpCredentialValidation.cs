using YuMes.Agentic.Mcp.Authentication;
using YuMes.Domain.Enums;

namespace YuMes.Application.McpServers.Helpers;

internal static class McpCredentialValidation
{
    public static bool IsValid(McpAuthenticationType type, McpCredential? credential, DateTimeOffset? expiresAtUtc) =>
        !(expiresAtUtc <= DateTimeOffset.UtcNow) && ((type, credential) switch
        {
            (McpAuthenticationType.BearerToken, BearerCredential bearer) =>
                McpBearerTokenValidation.IsValid(bearer.Token, expiresAtUtc),
            (McpAuthenticationType.Basic, BasicCredential basic) =>
                !string.IsNullOrWhiteSpace(basic.Username) && basic.Username.Length <= 1024 &&
                !basic.Username.Contains(':') && !basic.Username.Any(char.IsControl) &&
                !string.IsNullOrEmpty(basic.Password) && basic.Password.Length <= 8192 &&
                !basic.Password.Any(char.IsControl),
            (McpAuthenticationType.ApiKey, ApiKeyCredential key) =>
                ApiKeyHeaderPolicy.IsAllowed(key.HeaderName) &&
                !string.IsNullOrWhiteSpace(key.Key) && key.Key.Length <= 8192 &&
                key.Key.All(c => c >= 32 && c <= 126),
            _ => false
        });
}
