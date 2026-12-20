using System.Text.Json;
using YuMes.Agentic.Mcp.Authentication;
using YuMes.Domain.Enums;
using YuMes.Domain.Services;

namespace YuMes.Application.McpServers.Helpers;

internal static class McpCredentialProtection
{
    public static string Protect(ISecretProtector protector, Guid projectId, Guid serverId, string endpoint,
        McpAuthenticationType type, McpCredential credential)
    {
        var purpose = $"mcp:{projectId:D}:{serverId:D}:{endpoint}";
        return (type, credential) switch
        {
            (McpAuthenticationType.BearerToken, BearerCredential bearer) =>
                protector.Protect(bearer.Token, purpose),
            (McpAuthenticationType.Basic, BasicCredential basic) =>
                protector.Protect(JsonSerializer.Serialize(basic), $"{purpose}:{type}"),
            (McpAuthenticationType.ApiKey, ApiKeyCredential key) =>
                protector.Protect(JsonSerializer.Serialize(key), $"{purpose}:{type}"),
            _ => throw new ArgumentException("Invalid authentication settings.")
        };
    }
}
