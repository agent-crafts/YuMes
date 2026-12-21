namespace YuMes.Web.ViewModels.Shared;

public sealed record ProfileNavigationItem(string Label, string Icon, string Url, bool Selected, string? McpTab = null, string? ProjectTab = null);
public sealed record ProfileNavigationModel(string Label, IReadOnlyList<ProfileNavigationItem> Items);
