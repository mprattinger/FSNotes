using Markdig;
using Markdig.Renderers;
using Markdig.Renderers.Html;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;

namespace FSNotes.UI.Common.Markdown;

/// <summary>
/// Turns note markdown into HTML for the view mode.
/// Raw HTML in the markdown is not rendered (shown as text) and links/images may only use
/// http(s), mailto or relative URLs, so a note cannot inject script into the page.
/// </summary>
public static class MarkdownRenderer
{
    private static readonly MarkdownPipeline Pipeline = new MarkdownPipelineBuilder()
        .UseAdvancedExtensions()   //tables, task lists, auto links, footnotes, ...
        .DisableHtml()
        .Build();

    private static readonly HashSet<string> SafeSchemes = new(StringComparer.OrdinalIgnoreCase)
    {
        Uri.UriSchemeHttp, Uri.UriSchemeHttps, Uri.UriSchemeMailto,
    };

    public static string ToHtml(string? markdown)
    {
        var document = Markdig.Markdown.Parse(markdown ?? "", Pipeline);

        foreach (var link in document.Descendants<LinkInline>())
        {
            if (!IsSafeUrl(link.Url))
            {
                link.Url = "";
                continue;
            }

            //External links open in a new tab so the note stays open
            if (!link.IsImage && IsExternal(link.Url))
            {
                var attributes = link.GetAttributes();
                attributes.AddPropertyIfNotExist("target", "_blank");
                attributes.AddPropertyIfNotExist("rel", "noopener noreferrer");
            }
        }

        foreach (var autolink in document.Descendants<AutolinkInline>())
        {
            if (!autolink.IsEmail && !IsSafeUrl(autolink.Url))
                autolink.Url = "";
        }

        using var writer = new StringWriter();
        var renderer = new HtmlRenderer(writer);
        Pipeline.Setup(renderer);
        renderer.Render(document);
        writer.Flush();
        return writer.ToString();
    }

    internal static bool IsSafeUrl(string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
            return true;

        //Relative URLs (e.g. /images/{id}, #anchor) are fine; absolute ones need a safe scheme
        return !Uri.TryCreate(url.Trim(), UriKind.Absolute, out var uri)
            || SafeSchemes.Contains(uri.Scheme)
            //On Windows "/images/x" parses as an absolute file:// URI
            || (uri.IsFile && url.TrimStart().StartsWith('/'));
    }

    private static bool IsExternal(string? url)
        => Uri.TryCreate(url, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
}
