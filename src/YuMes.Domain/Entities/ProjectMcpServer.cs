using System.Text.Json;

namespace YuMes.Domain.Entities;

/// <summary>Non-secret integration settings and activation for one project.</summary>
public sealed class ProjectMcpServer : Base
{
    public const int SettingsLimit = 8000;

    private ProjectMcpServer(Guid projectId, Guid mcpServerId, bool isEnabled, string settings)
    {
        ProjectId = projectId != Guid.Empty ? projectId : throw new ArgumentException("Project is required.");
        McpServerId = mcpServerId != Guid.Empty ? mcpServerId : throw new ArgumentException("Integration is required.");
        Update(isEnabled, settings);
    }

    public Guid ProjectId { get; private set; }
    public Guid McpServerId { get; private set; }
    public bool IsEnabled { get; private set; }
    public string Settings { get; private set; } = "{}";
    public string? ProtectedCredential { get; private set; }
    public DateTimeOffset? ExpiresAtUtc { get; private set; }

    public void ConfigureCredential(string protectedCredential, DateTimeOffset? expiresAtUtc)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(protectedCredential);
        if (expiresAtUtc <= DateTimeOffset.UtcNow)
            throw new ArgumentException("Credential has expired.", nameof(expiresAtUtc));
        ProtectedCredential = protectedCredential;
        ExpiresAtUtc = expiresAtUtc?.ToUniversalTime();
        MarkUpdated();
    }

    public void RemoveCredential()
    {
        ProtectedCredential = null;
        ExpiresAtUtc = null;
        MarkUpdated();
    }

    public static ProjectMcpServer Create(Guid projectId, Guid mcpServerId, bool isEnabled, string settings) =>
        new(projectId, mcpServerId, isEnabled, settings);

    public void Update(bool isEnabled, string settings)
    {
        if (string.IsNullOrWhiteSpace(settings) || settings.Length > SettingsLimit)
            throw new ArgumentException("Provide a valid settings object.", nameof(settings));
        try
        {
            using var document = JsonDocument.Parse(settings, new JsonDocumentOptions { MaxDepth = 4 });
            if (document.RootElement.ValueKind != JsonValueKind.Object ||
                document.RootElement.EnumerateObject().Any(p => p.Value.ValueKind != JsonValueKind.String ||
                    string.IsNullOrWhiteSpace(p.Name)) ||
                document.RootElement.EnumerateObject().Select(p => p.Name).Distinct(StringComparer.Ordinal).Count() !=
                document.RootElement.EnumerateObject().Count())
                throw new ArgumentException("Settings must contain unique names and string values.", nameof(settings));
        }
        catch (JsonException ex) { throw new ArgumentException("Invalid settings JSON.", nameof(settings), ex); }

        IsEnabled = isEnabled;
        Settings = settings.Trim();
        MarkUpdated();
    }
}
