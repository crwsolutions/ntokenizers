using NTokenizers.ToHtml;

namespace NTokenizers.Tests.ToHtml;

/// <summary>
/// Tests for custom containers: <c>::: name</c> fenced div blocks (Markdown Extra, Obsidian
/// callouts, MkDocs admonitions). Containers are an extension feature (CommonMark has none);
/// these tests define the intended streaming behavior: the opening token streams the container
/// content as a full markdown sub-document and the writer closes the div when the content
/// sub-document completes at the closing <c>:::</c> line (or at end of stream when the
/// container is unclosed). The closing fence emits no HTML of its own.
/// </summary>
public class CustomContainersTests
{
    [Fact]
    public void ContainerRendersAsDivWithContent()
    {
        var input = "::: warning\nCareful!\n:::";
        var html = MarkdownConverter.ToHtml(input).Replace("\r\n", "\n");
        Assert.Equal("<div class=\"tok-container tok-container-warning\">\n<p>Careful!</p>\n</div>", html);
    }

    [Fact]
    public void ContainerNameComesFromTheOpeningLine()
    {
        var input = ":::  note  \nhello\n:::";
        var html = MarkdownConverter.ToHtml(input).Replace("\r\n", "\n");
        Assert.Equal("<div class=\"tok-container tok-container-note\">\n<p>hello</p>\n</div>", html);
    }

    [Fact]
    public void EmptyContainerRendersAsEmptyDiv()
    {
        var input = "::: note\n:::";
        var html = MarkdownConverter.ToHtml(input).Replace("\r\n", "\n");
        Assert.Equal("<div class=\"tok-container tok-container-note\">\n</div>", html);
    }

    [Fact]
    public void UnclosedContainerRunsToEndOfStream()
    {
        var input = "::: note\nhello";
        var html = MarkdownConverter.ToHtml(input).Replace("\r\n", "\n");
        Assert.Equal("<div class=\"tok-container tok-container-note\">\n<p>hello</p>\n</div>", html);
    }

    [Fact]
    public void ContentAfterTheContainerIsOutsideIt()
    {
        var input = "::: note\nhello\n:::\nafter";
        var html = MarkdownConverter.ToHtml(input).Replace("\r\n", "\n");
        Assert.Equal("<div class=\"tok-container tok-container-note\">\n<p>hello</p>\n</div>\n<p>after</p>", html);
    }

    [Fact]
    public void NestedContainersRenderAsNestedDivs()
    {
        var input = "::: outer\n::: inner\nx\n:::\ny\n:::";
        var html = MarkdownConverter.ToHtml(input).Replace("\r\n", "\n");
        Assert.Equal(
            "<div class=\"tok-container tok-container-outer\">\n" +
            "<div class=\"tok-container tok-container-inner\">\n<p>x</p>\n</div>\n" +
            "<p>y</p>\n" +
            "</div>",
            html);
    }

    [Fact]
    public void HeadingsRenderInsideTheContainer()
    {
        var input = "::: note\n# Title\n:::";
        var html = MarkdownConverter.ToHtml(input).Replace("\r\n", "\n");
        Assert.Equal("<div class=\"tok-container tok-container-note\">\n<h1>Title</h1>\n</div>", html);
    }

    [Fact]
    public void ListsRenderInsideTheContainer()
    {
        var input = "::: note\n- one\n- two\n\n:::\nafter";
        var html = MarkdownConverter.ToHtml(input).Replace("\r\n", "\n");
        Assert.Equal(
            "<div class=\"tok-container tok-container-note\">\n" +
            "<ul>\n<li>\n<p>one</p>\n</li>\n<li>\n<p>two</p>\n</li>\n" +
            "</ul></div>\n" +
            "<p>after</p>",
            html);
    }

    [Fact]
    public void BlockquoteRendersInsideTheContainer()
    {
        var input = "::: note\n> quoted\n:::\nafter";
        var html = MarkdownConverter.ToHtml(input).Replace("\r\n", "\n");
        Assert.Equal(
            "<div class=\"tok-container tok-container-note\">\n" +
            "<blockquote>\n<p>quoted</p>\n</blockquote>\n" +
            "</div>\n" +
            "<p>after</p>",
            html);
    }

    [Fact]
    public void ContainerInsideBlockquoteRendersInsideTheQuote()
    {
        var input = "> ::: note\n> hello\n> :::\nafter";
        var html = MarkdownConverter.ToHtml(input).Replace("\r\n", "\n");
        Assert.Equal(
            "<blockquote>\n" +
            "<div class=\"tok-container tok-container-note\">\n<p>hello</p>\n</div>\n" +
            "</blockquote>\n" +
            "<p>after</p>",
            html);
    }

    [Fact]
    public void NestedContainersInsideBlockquote()
    {
        var input = "> ::: a\n> ::: b\n> x\n> :::\n> y\n> :::\nafter";
        var html = MarkdownConverter.ToHtml(input).Replace("\r\n", "\n");
        Assert.Equal(
            "<blockquote>\n" +
            "<div class=\"tok-container tok-container-a\">\n" +
            "<div class=\"tok-container tok-container-b\">\n<p>x</p>\n</div>\n" +
            "<p>y</p>\n" +
            "</div>\n" +
            "</blockquote>\n" +
            "<p>after</p>",
            html);
    }

    [Fact]
    public void StrayBareFenceIsLiteralText()
    {
        // Deviation-adjacent extension behavior: a bare ::: with no open container never
        // opens one (only a named line opens); the stray fence renders as literal text.
        var input = ":::\nhello";
        var html = MarkdownConverter.ToHtml(input).Replace("\r\n", "\n");
        Assert.Equal("<p>:::<br/>hello</p>", html);
    }

    [Fact]
    public void ContainerClassIsLowercasedForPaletteMatching()
    {
        // The built-in callout palettes target lowercased classes, so the writer
        // normalizes the container name (fence language ids follow the same precedent).
        var input = "::: Warning\nCareful!\n:::";
        var html = MarkdownConverter.ToHtml(input).Replace("\r\n", "\n");
        Assert.Equal("<div class=\"tok-container tok-container-warning\">\n<p>Careful!</p>\n</div>", html);
    }

    [Fact]
    public void CssIncludesContainerStyles()
    {
        var css = MarkdownConverter.GetCss();
        Assert.Contains(".tok-container", css);
    }

    [Fact]
    public void CssIncludesCalloutPalettes()
    {
        var css = MarkdownConverter.GetCss();
        Assert.Contains(".tok-container-note, .tok-container-info", css);
        Assert.Contains(".tok-container-tip, .tok-container-hint", css);
        Assert.Contains(".tok-container-important", css);
        Assert.Contains(".tok-container-warning, .tok-container-caution", css);
        Assert.Contains(".tok-container-danger, .tok-container-error", css);
    }
}