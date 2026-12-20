using YuMes.Domain.Catalogs;
using YuMes.Web.ViewModels.Shared;
using YuMes.Web.ViewModels.Agents;
using YuMes.Web.ViewModels.Authentication;
using YuMes.Web.ViewModels.Departments;
using YuMes.Web.ViewModels.Integrations;
using YuMes.Web.ViewModels.Projects;
using YuMes.Web.ViewModels.Teams;

namespace YuMes.IntegrationTests.Web;

public sealed class IconPickerModelTests
{
    [Fact]
    public void Connector_palette_offers_only_brand_icons_and_requires_an_explicit_selection()
    {
        var picker = IconPickerModel.ForMcpServer("server-cog");
        Assert.Equal(McpServerIcons.BrandOptions.Select(option => option.Id), picker.Options.Select(option => option.Id));
        Assert.All(picker.Options, option =>
        {
            Assert.True(McpServerIcons.IsBrand(option.Id));
            Assert.Equal(option.Id, option.BrandSymbol);
            Assert.Null(option.ImagePath);
            Assert.Null(option.SvgIcon);
        });
        Assert.Null(picker.Selected);
        Assert.Null(IconPickerModel.ForMcpServer("unknown").Selected);
        Assert.Null(IconPickerModel.ForMcpServer(null).Selected);
        Assert.True(McpServerIcons.IsValid("server-cog"));
        Assert.False(McpServerIcons.IsBrand("server-cog"));
        Assert.Equal("server-cog", IconPickerModel.ForMcpServerIcon("server-cog").SvgIcon);
    }

    [Theory]
    [InlineData("github", "GitHub")]
    [InlineData("jira", "Jira")]
    [InlineData("googledrive", "Google Drive")]
    public void Brand_icons_use_the_same_local_asset_in_the_palette_and_server_views(string id, string label)
    {
        var option = IconPickerModel.ForMcpServerIcon(id);
        Assert.True(McpServerIcons.IsValid(id));
        Assert.Equal(label, option.Label);
        Assert.Equal(id, option.BrandSymbol);
        Assert.Equal("~/images/connectors/brands.svg", IconPickerModel.BrandSpritePath);
        Assert.Null(option.ImagePath);
        Assert.Null(option.SvgIcon);
        Assert.Equal(option, IconPickerModel.ForMcpServer(id).Selected);
    }

    [Fact]
    public void Connector_catalog_preserves_unique_storage_safe_ids_and_generic_fallback()
    {
        Assert.Equal(McpServerIcons.All.Count, McpServerIcons.All.Distinct(StringComparer.Ordinal).Count());
        Assert.All(McpServerIcons.All, id => Assert.InRange(id.Length, 1, McpServerIcons.MaxLength));
        Assert.Equal(McpServerIcons.Default, IconPickerModel.ForMcpServerIcon("../untrusted").SvgIcon);
        Assert.Null(IconPickerModel.ForMcpServerIcon(null).BrandSymbol);
    }

    [Fact]
    public void Member_palette_preserves_avatar_ids_and_unselected_state()
    {
        var picker = IconPickerModel.ForTeamMember("avatar-02");
        Assert.Equal(TeamMemberAvatars.All, picker.Options.Select(option => option.Id));
        Assert.Equal("~/images/avatars/avatar-02.svg", picker.Selected?.ImagePath);
        Assert.Null(IconPickerModel.ForTeamMember(null).Selected);
    }
}
