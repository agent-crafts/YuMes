using Ganss.Xss;
using Markdig;

namespace YuMes.Web.Playground;

internal static class PlaygroundMarkdown
{
    private static readonly MarkdownPipeline Pipeline = new MarkdownPipelineBuilder()
        .DisableHtml()
        .UsePipeTables()
        .UseAutoLinks()
        .Build();

    public static string Render(string markdown)
    {
        var sanitizer = new HtmlSanitizer();
        sanitizer.AllowedTags.Clear();
        sanitizer.AllowedTags.UnionWith(
        [
            "p", "br", "h1", "h2", "h3", "h4", "h5", "h6", "strong", "em", "del", "ul", "ol",
            "li", "blockquote", "pre", "code", "table", "thead", "tbody", "tr", "th", "td", "hr", "a"
        ]);
        sanitizer.AllowedAttributes.Clear();
        sanitizer.AllowedAttributes.UnionWith(["href", "class"]);

        return sanitizer.Sanitize(Markdown.ToHtml(markdown, Pipeline));
    }
}
