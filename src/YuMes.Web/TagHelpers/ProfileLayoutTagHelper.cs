using Microsoft.AspNetCore.Razor.TagHelpers;

namespace YuMes.Web.TagHelpers;

[HtmlTargetElement("profile-layout")]
public sealed class ProfileLayoutTagHelper : TagHelper
{
    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "div";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.Attributes.SetAttribute("class", "integration-settings-layout");
    }
}
