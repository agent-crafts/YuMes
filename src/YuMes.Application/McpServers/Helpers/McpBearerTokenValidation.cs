namespace YuMes.Application.McpServers.Helpers;

internal static class McpBearerTokenValidation
{
    public static bool IsValid(string? token, DateTimeOffset? expiresAtUtc) =>
        !string.IsNullOrWhiteSpace(token) && token.Length <= 8192 &&
        token.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '.' or '_' or '~' or '+' or '/' or '=') &&
        !(expiresAtUtc <= DateTimeOffset.UtcNow);
}
