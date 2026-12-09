using NTokenizers.ToHtml;

namespace NTokenizers.Tests.ToHtml;

/// <summary>
/// Tests for footnote support: [^id] references and [^id]: definition blocks.
/// Footnotes are an extension feature (CommonMark has none); these tests define the
/// intended streaming behavior: both references and definitions are written as their
/// tokens arrive — nothing is buffered. A reference is an anchor the browser resolves
/// at render time.
/// </summary>
public class FootnotesTests
{
    private const string Ref1 = "<sup class=\"tok-footnote\"><a href=\"#fn-1\" id=\"fnref-1\">[1]</a></sup>";

    private const string Label1 = "<p class=\"footnote-label\"><a href=\"#fnref-1\">[1]</a></p>";

    [Fact]
    public void ReferenceRendersAsSuperscriptAnchor()
    {
        var input = "See[^1].";
        var html = MarkdownConverter.ToHtml(input).Replace("\r\n", "\n");
        Assert.Equal($"<p>See{Ref1}.</p>", html);
    }

    [Fact]
    public void ReferenceWithWordIdentifier()
    {
        var input = "See[^note].";
        var html = MarkdownConverter.ToHtml(input).Replace("\r\n", "\n");
        Assert.Equal("<p>See<sup class=\"tok-footnote\"><a href=\"#fn-note\" id=\"fnref-note\">[note]</a></sup>.</p>", html);
    }

    [Fact]
    public void DefinitionRendersInPlace()
    {
        var input = "[^1]: the note";
        var html = MarkdownConverter.ToHtml(input).Replace("\r\n", "\n");
        // The definition is a container: its content is a full markdown sub-document, so
        // the content renders as a paragraph inside the footnote container div, after the
        // identifier line that mirrors the reference marker and links back to it.
        Assert.Equal($"<div class=\"footnote\" id=\"fn-1\">\n{Label1}\n<p>the note</p>\n</div>", html);
    }

    [Fact]
    public void ReferenceAndDefinitionInOneDocument()
    {
        var input = "See[^1].\n\n[^1]: the note";
        var html = MarkdownConverter.ToHtml(input).Replace("\r\n", "\n");
        Assert.Equal($"<p>See{Ref1}.</p>\n<div class=\"footnote\" id=\"fn-1\">\n{Label1}\n<p>the note</p>\n</div>", html);
    }

    [Fact]
    public void MultiLineDefinitionContent()
    {
        var input = "[^1]: first\nsecond";
        var html = MarkdownConverter.ToHtml(input).Replace("\r\n", "\n");
        // The definition's content is one sub-paragraph (the inner soft break stays a
        // soft break), rendered inside the footnote container div.
        Assert.Equal($"<div class=\"footnote\" id=\"fn-1\">\n{Label1}\n<p>first<br/>second</p>\n</div>", html);
    }

    [Fact]
    public void MultipleDefinitionsRenderAsTheyArrive()
    {
        var input = "[^b]: second\n\n[^a]: first";
        var html = MarkdownConverter.ToHtml(input).Replace("\r\n", "\n");
        var bPos = html.IndexOf("fn-b", StringComparison.Ordinal);
        var aPos = html.IndexOf("fn-a", StringComparison.Ordinal);
        Assert.True(bPos >= 0 && aPos > bPos, "Definitions are written where they arrive, in source order.");
    }

    [Fact]
    public void DanglingReferenceStillEmitsAnchor()
    {
        // Deviation: a reference whose definition never appears still emits its anchor;
        // resolution is left to the browser, so the anchor simply does not navigate.
        var input = "See[^x].";
        var html = MarkdownConverter.ToHtml(input).Replace("\r\n", "\n");
        Assert.Equal("<p>See<sup class=\"tok-footnote\"><a href=\"#fn-x\" id=\"fnref-x\">[x]</a></sup>.</p>", html);
        Assert.DoesNotContain("class=\"footnote\"", html);
    }

    [Fact]
    public void EmptyIdIsNotAReference()
    {
        var input = "[^] not a reference";
        var html = MarkdownConverter.ToHtml(input).Replace("\r\n", "\n");
        Assert.Equal("<p>[^] not a reference</p>", html);
    }

    [Fact]
    public void ReferenceWithSpaceIsNotAReference()
    {
        var input = "[^a b]";
        var html = MarkdownConverter.ToHtml(input).Replace("\r\n", "\n");
        Assert.Equal("<p>[^a b]</p>", html);
    }

    [Fact]
    public void ReferenceFollowedByParenIsALink()
    {
        var input = "[^a](url)";
        var html = MarkdownConverter.ToHtml(input).Replace("\r\n", "\n");
        Assert.Contains("<a href=\"url\">", html);
        Assert.DoesNotContain("tok-footnote", html);
    }

    [Fact]
    public void ReferenceInsideBlockquote()
    {
        var input = "> See[^1].";
        var html = MarkdownConverter.ToHtml(input).Replace("\r\n", "\n");
        Assert.Equal($"<blockquote>\n<p>See{Ref1}.</p>\n</blockquote>", html);
    }

    [Fact]
    public void DefinitionInsideBlockquoteRendersInsideTheQuote()
    {
        var input = "> [^1]: quoted note";
        var html = MarkdownConverter.ToHtml(input).Replace("\r\n", "\n");
        Assert.Equal($"<blockquote>\n<div class=\"footnote\" id=\"fn-1\">\n{Label1}\n<p>quoted note</p>\n</div>\n</blockquote>", html);
    }

    [Fact]
    public void ReferenceInsideListItem()
    {
        var input = "- item[^1]";
        var html = MarkdownConverter.ToHtml(input).Replace("\r\n", "\n");
        Assert.Contains(Ref1, html);
    }

    [Fact]
    public void CssIncludesFootnoteStyles()
    {
        var css = MarkdownConverter.GetCss();
        Assert.Contains(".tok-footnote", css);
        Assert.Contains(".footnote", css);
        Assert.Contains(".footnote-label", css);
    }
}