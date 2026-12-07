using FSNotes.UI.Common.Markdown;

namespace FSNotes.Tests;

public class MarkdownRendererTests
{
    [Fact]
    public void Headings_and_emphasis_are_rendered()
    {
        var html = MarkdownRenderer.ToHtml("# Title\n\nSome **bold** text");

        Assert.Contains("<h1", html);
        Assert.Contains("<strong>bold</strong>", html);
    }

    [Fact]
    public void Images_from_the_image_endpoint_are_rendered()
    {
        var html = MarkdownRenderer.ToHtml("![Image](/images/01a2512f-aadf-78d6-832c-855f780a5b29)");

        Assert.Contains("<img src=\"/images/01a2512f-aadf-78d6-832c-855f780a5b29\"", html);
    }

    [Fact]
    public void Raw_html_is_not_rendered()
    {
        var html = MarkdownRenderer.ToHtml("<script>alert(1)</script>\n\ntext <b onclick=\"x()\">b</b>");

        Assert.DoesNotContain("<script", html);
        Assert.DoesNotContain("<b ", html);
    }

    [Theory]
    [InlineData("[x](javascript:alert(1))")]
    [InlineData("[x](JavaScript:alert(1))")]
    [InlineData("![x](data:text/html;base64,PHNjcmlwdD4=)")]
    [InlineData("<javascript:alert(1)>")]
    public void Unsafe_urls_are_removed(string markdown)
    {
        var html = MarkdownRenderer.ToHtml(markdown);

        Assert.DoesNotContain("javascript:", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("data:", html, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void External_links_open_in_a_new_tab()
    {
        var html = MarkdownRenderer.ToHtml("[site](https://example.com)");

        Assert.Contains("target=\"_blank\"", html);
        Assert.Contains("rel=\"noopener noreferrer\"", html);
    }

    [Fact]
    public void Internal_links_stay_in_the_app()
    {
        var html = MarkdownRenderer.ToHtml("[other](/notes/01a2512f-6094-7294-9686-b79afbde3abe)");

        Assert.Contains("href=\"/notes/01a2512f-6094-7294-9686-b79afbde3abe\"", html);
        Assert.DoesNotContain("target=", html);
    }

    [Fact]
    public void Tables_and_task_lists_are_supported()
    {
        var html = MarkdownRenderer.ToHtml("| a | b |\n|---|---|\n| 1 | 2 |\n\n- [x] done\n- [ ] open");

        Assert.Contains("<table", html);
        Assert.Contains("type=\"checkbox\"", html);
    }
}
