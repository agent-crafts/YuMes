using Microsoft.AspNetCore.Razor.TagHelpers;

namespace YuMes.Web.TagHelpers;

[HtmlTargetElement("shared-modal")]
public sealed class ModalTagHelper : TagHelper
{
    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "dialog";
        output.TagMode = TagMode.StartTagAndEndTag;
        var classes = output.Attributes["class"]?.Value?.ToString();
        output.Attributes.SetAttribute("class", string.IsNullOrWhiteSpace(classes)
            ? "studio-profile-dialog" : $"studio-profile-dialog {classes}");
        output.Attributes.SetAttribute("data-shared-modal", "");
    }
}

[HtmlTargetElement("modal-footer")]
public sealed class ModalFooterTagHelper : TagHelper
{
    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "div";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.Attributes.SetAttribute("class", "studio-footer");
    }
}
