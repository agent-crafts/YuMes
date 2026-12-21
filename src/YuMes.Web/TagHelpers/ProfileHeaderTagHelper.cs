using Microsoft.AspNetCore.Razor.TagHelpers;
namespace YuMes.Web.TagHelpers;
[HtmlTargetElement("profile-header")]
public sealed class ProfileHeaderTagHelper : TagHelper
{
    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "div";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.Attributes.SetAttribute("class", "panelhead studio-profile-hero flex-wrap border-0");
    }
}
