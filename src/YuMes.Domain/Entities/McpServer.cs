using YuMes.Domain.Catalogs;
using YuMes.Domain.Enums;

namespace YuMes.Domain.Entities;

public sealed class McpServer : Base
{
    public const int NameLimit = 100;
    public const int EndpointLimit = 2048;

    private McpServer(string name, string endpoint)
    {
        Name = Agent.ValidateText(name, NameLimit, nameof(name));
        Endpoint = ValidateEndpoint(endpoint);
    }

    private static string ValidateEndpoint(string endpoint)
    {
        if (string.IsNullOrWhiteSpace(endpoint) || endpoint.Length > EndpointLimit ||
            !Uri.TryCreate(endpoint, UriKind.Absolute, out var uri) ||
            uri.Scheme != Uri.UriSchemeHttps || string.IsNullOrEmpty(uri.Host) ||
            !string.IsNullOrEmpty(uri.UserInfo) || !string.IsNullOrEmpty(uri.Fragment))
            throw new ArgumentException("An absolute HTTPS endpoint without credentials or fragment is required.", nameof(endpoint));
        return endpoint;
    }

    public string Name { get; private set; }
    public string Endpoint { get; private set; }
    public bool IsActive { get; private set; } = true;
    public string Icon { get; private set; } = McpServerIcons.Default;

    public McpAuthenticationType AuthenticationType { get; private set; }
    public static McpServer Create(string name, string endpoint,
        McpAuthenticationType authenticationType = McpAuthenticationType.None,
        string icon = McpServerIcons.Default)
    {
        ValidateSettings(authenticationType, icon);
        return new McpServer(name, endpoint) { AuthenticationType = authenticationType, Icon = icon };
    }

    public void UpdateSettings(string name, string endpoint, McpAuthenticationType authenticationType, string icon)
    {
        var validatedName = Agent.ValidateText(name, NameLimit, nameof(name));
        var validatedEndpoint = ValidateEndpoint(endpoint);
        ValidateSettings(authenticationType, icon);

        Name = validatedName;
        Endpoint = validatedEndpoint;
        AuthenticationType = authenticationType;
        Icon = icon;
        MarkUpdated();
    }

    private static void ValidateSettings(McpAuthenticationType authenticationType, string icon)
    {
        if (!Enum.IsDefined(authenticationType))
            throw new ArgumentOutOfRangeException(nameof(authenticationType));
        if (!McpServerIcons.IsValid(icon))
            throw new ArgumentException("Unknown MCP server icon.", nameof(icon));
    }

    public void SoftDelete()
    {
        if (!IsActive) return;
        IsActive = false;
        MarkUpdated();
    }
}
