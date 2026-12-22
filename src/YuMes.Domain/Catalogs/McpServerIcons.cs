namespace YuMes.Domain.Catalogs;

public sealed record McpServerIconOption(string Id, string Label, bool IsBrandIcon = false);

public static class McpServerIcons
{
    public const string Default = "tool-mcp";
    public const int MaxLength = 32;

    public static IReadOnlyList<McpServerIconOption> Options { get; } = Array.AsReadOnly(new McpServerIconOption[]
    {
        new(Default, "Integration"),
        new("server-cog", "Server"),
        new("tool-http", "Globe"),
        new("tools", "Tools"),
        new("code-xml", "Code"),
        new("shield-check", "Security"),

        new("github", "GitHub", IsBrandIcon: true),
        new("gitlab", "GitLab", IsBrandIcon: true),
        new("bitbucket", "Bitbucket", IsBrandIcon: true),
        new("jira", "Jira", IsBrandIcon: true),
        new("confluence", "Confluence", IsBrandIcon: true),
        new("linear", "Linear", IsBrandIcon: true),
        new("notion", "Notion", IsBrandIcon: true),
        new("trello", "Trello", IsBrandIcon: true),
        new("asana", "Asana", IsBrandIcon: true),
        new("clickup", "ClickUp", IsBrandIcon: true),
        new("googledrive", "Google Drive", IsBrandIcon: true),
        new("googledocs", "Google Docs", IsBrandIcon: true),
        new("googlesheets", "Google Sheets", IsBrandIcon: true),
        new("gmail", "Gmail", IsBrandIcon: true),
        new("googlecalendar", "Google Calendar", IsBrandIcon: true),
        new("slack", "Slack", IsBrandIcon: true),
        new("discord", "Discord", IsBrandIcon: true),
        new("zoom", "Zoom", IsBrandIcon: true),
        new("fde", "FDE", IsBrandIcon: true),
        new("figma", "Figma", IsBrandIcon: true),
        new("dropbox", "Dropbox", IsBrandIcon: true),
        new("salesforce", "Salesforce", IsBrandIcon: true),
        new("hubspot", "HubSpot", IsBrandIcon: true),
        new("zendesk", "Zendesk", IsBrandIcon: true),
        new("stripe", "Stripe", IsBrandIcon: true),
        new("microsoftsqlserver", "Microsoft SQL Server", IsBrandIcon: true),
        new("postgresql", "PostgreSQL", IsBrandIcon: true),
        new("mongodb", "MongoDB", IsBrandIcon: true),
        new("redis", "Redis", IsBrandIcon: true),
        new("docker", "Docker", IsBrandIcon: true),
        new("kubernetes", "Kubernetes", IsBrandIcon: true),
        new("cloudflare", "Cloudflare", IsBrandIcon: true),
        new("vercel", "Vercel", IsBrandIcon: true),
        new("sentry", "Sentry", IsBrandIcon: true),
        new("grafana", "Grafana", IsBrandIcon: true),
        new("datadog", "Datadog", IsBrandIcon: true),
        new("elasticsearch", "Elasticsearch", IsBrandIcon: true),
        new("n8n", "n8n", IsBrandIcon: true),
        new("zapier", "Zapier", IsBrandIcon: true),
        new("airtable", "Airtable", IsBrandIcon: true),
        new("microsoftazure", "Microsoft Azure", IsBrandIcon: true),
        new("azuredevops", "Azure DevOps", IsBrandIcon: true),
        new("googlecloud", "Google Cloud", IsBrandIcon: true),
        new("firebase", "Firebase", IsBrandIcon: true),
        new("supabase", "Supabase", IsBrandIcon: true)
    });

    // Legacy generic IDs remain valid for existing records and older import flows.
    public static IReadOnlyList<McpServerIconOption> BrandOptions { get; } =
        Array.AsReadOnly(Options.Where(option => option.IsBrandIcon).ToArray());

    public static bool IsBrand(string? icon) => BrandOptions.Any(option => string.Equals(option.Id, icon, StringComparison.Ordinal));

    public static IReadOnlyList<string> All { get; } = Array.AsReadOnly(Options.Select(option => option.Id).ToArray());

    public static bool IsValid(string? icon) => icon is not null && All.Contains(icon, StringComparer.Ordinal);
    public static string ForDisplay(string? icon) => string.Equals(icon, "hq", StringComparison.OrdinalIgnoreCase)
        ? "fde" : IsValid(icon) ? icon! : Default;
}
