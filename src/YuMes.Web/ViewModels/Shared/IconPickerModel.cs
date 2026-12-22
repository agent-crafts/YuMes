using YuMes.Domain.Catalogs;

namespace YuMes.Web.ViewModels.Shared;

public sealed record IconPickerOption(string Id, string Label, string? ImagePath = null, string? SvgIcon = null, string? BrandSymbol = null);

public sealed record IconPickerModel(
    string FieldName,
    string TriggerLabel,
    string PaletteLabel,
    IReadOnlyList<IconPickerOption> Options,
    string? SelectedId,
    string FallbackIcon,
    bool CompactImages = false)
{
    public const string BrandSpritePath = "~/images/connectors/brands.svg";

    public IconPickerOption? Selected => Options.FirstOrDefault(option => option.Id == SelectedId);

    public static IconPickerModel ForTeamMember(string? selected) => new(
        "Icon", "Choose member avatar", "Choose avatar",
        TeamMemberAvatars.All.Select(id => new IconPickerOption(id, id, $"~/images/avatars/{id}.svg")).ToArray(),
        selected, "users");

    public static IconPickerModel ForMcpServer(string? selected) => new(
        "icon", "Choose integration icon", "Choose icon",
        McpServerIcons.BrandOptions.Select(ToConnectorOption).ToArray(),
        McpServerIcons.IsBrand(McpServerIcons.ForDisplay(selected)) ? McpServerIcons.ForDisplay(selected) : null,
        McpServerIcons.Default, CompactImages: true);

    public static IconPickerOption ForMcpServerIcon(string? selected) =>
        ToConnectorOption(McpServerIcons.Options.First(icon => icon.Id == McpServerIcons.ForDisplay(selected)));

    private static IconPickerOption ToConnectorOption(McpServerIconOption icon) => icon.IsBrandIcon
        ? new(icon.Id, icon.Label, BrandSymbol: icon.Id)
        : new(icon.Id, icon.Label, SvgIcon: icon.Id);
}
