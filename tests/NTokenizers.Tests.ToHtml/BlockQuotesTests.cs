using NTokenizers.ToHtml;

namespace NTokenizers.Tests.ToHtml;

/// <summary>
/// Blockquote rendering tests for <see cref="MarkdownConverter.ToHtml"/>. The blockquote
/// token streams its content as a full markdown sub-document, so the quote content is
/// rendered exactly like top-level markdown. Where the streaming grammar deviates from the
/// CommonMark spec 0.31.2 reference output, the expectation follows the faithful output of
/// the actual token stream and the deviation is documented in a comment.
/// Source (spec reference): https://spec.commonmark.org/0.31.2/#block-quotes
/// </summary>
public class BlockQuotesTests
{
    [Fact]
    public void Example_228()
    {
        var input = "># Foo\n>bar\n> baz";
        var html = MarkdownConverter.ToHtml(input).Replace("\r\n", "\n");
        Assert.Equal("<blockquote>\n<h1>Foo</h1>\n<p>bar<br/>baz</p>\n</blockquote>", html);
    }

    [Fact]
    public void Example_229()
    {
        var input = "   > # Foo\n   > bar\n > baz";
        var html = MarkdownConverter.ToHtml(input).Replace("\r\n", "\n");
        // Matches the CommonMark spec: up to three leading spaces before the '>' are part
        // of the blockquote marker, so all three lines belong to one blockquote.
        Assert.Equal("<blockquote>\n<h1>Foo</h1>\n<p>bar<br/>baz</p>\n</blockquote>", html);
    }

    [Fact]
    public void Example_230()
    {
        var input = "    > # Foo\n    > bar\n    > baz";
        var html = MarkdownConverter.ToHtml(input).Replace("\r\n", "\n");
        // Deviation: four leading columns make this a top-level indented code block (unchanged behavior).
        Assert.Equal("<pre><code>&gt; # Foo\n&gt; bar\n&gt; baz\n</code></pre>", html);
    }

    [Fact]
    public void Example_231()
    {
        var input = "> # Foo\n> bar\nbaz";
        var html = MarkdownConverter.ToHtml(input).Replace("\r\n", "\n");
        Assert.Equal("<blockquote>\n<h1>Foo</h1>\n<p>bar<br/>baz</p>\n</blockquote>", html);
    }

    [Fact]
    public void Example_232()
    {
        var input = "> bar\nbaz\n> foo";
        var html = MarkdownConverter.ToHtml(input).Replace("\r\n", "\n");
        // Lazy continuation: the unquoted lines stay inside the quote's paragraph.
        Assert.Equal("<blockquote>\n<p>bar<br/>baz<br/>foo</p>\n</blockquote>", html);
    }

    [Fact]
    public void Example_233()
    {
        var input = "> foo\n---";
        var html = MarkdownConverter.ToHtml(input).Replace("\r\n", "\n");
        Assert.Equal("<blockquote>\n<p>foo</p>\n</blockquote>\n<hr />", html);
    }

    [Fact]
    public void Example_234()
    {
        var input = "> - foo\n- bar";
        var html = MarkdownConverter.ToHtml(input).Replace("\r\n", "\n");
        Assert.Equal(
            "<blockquote>\n<ul>\n<li>\n<p>foo</p>\n</li>\n</ul></blockquote>\n" +
            "<ul>\n<li>\n<p>bar</p>\n</li>\n</ul>",
            html);
    }

    [Fact]
    public void Example_235()
    {
        var input = ">     foo\n    bar";
        var html = MarkdownConverter.ToHtml(input).Replace("\r\n", "\n");
        // Deviation: one indented code block inside the quote holds both lines (the
        // code content tokenizer reads the raw stream and knows no quote prefix).
        Assert.Equal("<blockquote>\n<pre><code>foo\nbar\n</code></pre>\n</blockquote>", html);
    }

    [Fact]
    public void Example_236()
    {
        var input = "> ```\nfoo\n```";
        var html = MarkdownConverter.ToHtml(input).Replace("\r\n", "\n");
        // Deviation: one code block inside the quote holds the content (the fence content
        // reads the raw stream until the bare ``` line or end of stream).
        Assert.Equal(
            "<blockquote>\n" +
            "<div class=\"code-block-container\">\n" +
            "<div class=\"code-block-header\">\n" +
            "<span class=\"code-block-language\"></span>\n" +
            "<button class=\"code-block-copy\" onclick=\"copyCode(this)\" title=\"Copy to clipboard\">Copy</button>\n" +
            "</div>\n" +
            "<pre><code class=\"language-\"><span class=\"tok-generic\">foo</span></code></pre>\n" +
            "</div>\n" +
            "</blockquote>",
            html);
    }

    [Fact]
    public void Example_237()
    {
        var input = "> foo\n    - bar";
        var html = MarkdownConverter.ToHtml(input).Replace("\r\n", "\n");
        // Lazy continuation while a paragraph is open: the four-space-indented line is part
        // of the paragraph, with its indentation preserved.
        Assert.Equal("<blockquote>\n<p>foo<br/>    - bar</p>\n</blockquote>", html);
    }

    [Fact]
    public void Example_238()
    {
        var input = ">";
        var html = MarkdownConverter.ToHtml(input).Replace("\r\n", "\n");
        Assert.Equal("<blockquote>\n</blockquote>", html);
    }

    [Fact]
    public void Example_239()
    {
        var input = ">\n>  \n> ";
        var html = MarkdownConverter.ToHtml(input).Replace("\r\n", "\n");
        // No content: the whitespace-only quoted lines produce no paragraph.
        Assert.Equal("<blockquote>\n</blockquote>", html);
    }

    [Fact]
    public void Example_240()
    {
        var input = ">\n> foo\n>  ";
        var html = MarkdownConverter.ToHtml(input).Replace("\r\n", "\n");
        // Trailing whitespace of the quoted line is preserved in the paragraph.
        Assert.Equal("<blockquote>\n<p>foo </p>\n</blockquote>", html);
    }

    [Fact]
    public void Example_241()
    {
        var input = "> foo\n\n> bar";
        var html = MarkdownConverter.ToHtml(input).Replace("\r\n", "\n");
        // A blank line (no prefix) ends the quote; the next quoted line starts a new one.
        Assert.Equal(
            "<blockquote>\n<p>foo</p>\n</blockquote>\n" +
            "<blockquote>\n<p>bar</p>\n</blockquote>",
            html);
    }

    [Fact]
    public void Example_242()
    {
        var input = "> foo\n> bar";
        var html = MarkdownConverter.ToHtml(input).Replace("\r\n", "\n");
        // Soft line break inside the quoted paragraph renders as <br/>, like top level.
        Assert.Equal("<blockquote>\n<p>foo<br/>bar</p>\n</blockquote>", html);
    }

    [Fact]
    public void Example_243()
    {
        var input = "> foo\n>\n> bar";
        var html = MarkdownConverter.ToHtml(input).Replace("\r\n", "\n");
        // A blank quoted line (prefix only) separates paragraphs inside the quote.
        Assert.Equal("<blockquote>\n<p>foo</p>\n<p>bar</p>\n</blockquote>", html);
    }

    [Fact]
    public void Example_244()
    {
        var input = "foo\n> bar";
        var html = MarkdownConverter.ToHtml(input).Replace("\r\n", "\n");
        Assert.Equal("<p>foo</p>\n<blockquote>\n<p>bar</p>\n</blockquote>", html);
    }

    [Fact]
    public void Example_245()
    {
        var input = "> aaa\n***\n> bbb";
        var html = MarkdownConverter.ToHtml(input).Replace("\r\n", "\n");
        Assert.Equal(
            "<blockquote>\n<p>aaa</p>\n</blockquote>\n" +
            "<hr />\n" +
            "<blockquote>\n<p>bbb</p>\n</blockquote>",
            html);
    }

    [Fact]
    public void Example_246()
    {
        var input = "> bar\nbaz";
        var html = MarkdownConverter.ToHtml(input).Replace("\r\n", "\n");
        Assert.Equal("<blockquote>\n<p>bar<br/>baz</p>\n</blockquote>", html);
    }

    [Fact]
    public void Example_247()
    {
        var input = "> bar\n\nbaz";
        var html = MarkdownConverter.ToHtml(input).Replace("\r\n", "\n");
        Assert.Equal("<blockquote>\n<p>bar</p>\n</blockquote>\n<p>baz</p>", html);
    }

    [Fact]
    public void Example_248()
    {
        var input = "> bar\n>\nbaz";
        var html = MarkdownConverter.ToHtml(input).Replace("\r\n", "\n");
        // The blank quoted line closes the paragraph; 'baz' (no prefix, no open paragraph)
        // ends the quote and belongs to the outer scope.
        Assert.Equal("<blockquote>\n<p>bar</p>\n</blockquote>\n<p>baz</p>", html);
    }

    [Fact]
    public void Example_249()
    {
        var input = "> > > foo\nbar";
        var html = MarkdownConverter.ToHtml(input).Replace("\r\n", "\n");
        Assert.Equal(
            "<blockquote>\n<blockquote>\n<blockquote>\n" +
            "<p>foo<br/>bar</p>\n" +
            "</blockquote>\n</blockquote>\n</blockquote>",
            html);
    }

    [Fact]
    public void Example_250()
    {
        var input = ">>> foo\n> bar\n>>baz";
        var html = MarkdownConverter.ToHtml(input).Replace("\r\n", "\n");
        // Spec-conform (CommonMark example 250): the three leading '>' markers open three
        // blockquotes, and the later lines with fewer markers are lazy continuation of the
        // innermost paragraph.
        Assert.Equal(
            "<blockquote>\n<blockquote>\n<blockquote>\n" +
            "<p>foo<br/>bar<br/>baz</p>\n" +
            "</blockquote>\n</blockquote>\n</blockquote>",
            html);
    }

    [Fact]
    public void Example_251()
    {
        var input = ">     code\n\n>    not code";
        var html = MarkdownConverter.ToHtml(input).Replace("\r\n", "\n");
        // Matches the CommonMark structure: a blank line carries no quote marker, so it ends
        // the quote and the following marked line opens a sibling quote (contract R2: the
        // tokenizer that owns a line emits its ending, and a container boundary never eats one).
        // Deviation: the second quote's indentation beyond the prefix is preserved.
        Assert.Equal(
            "<blockquote>\n<pre><code>code\n</code></pre>\n" +
            "</blockquote>\n" +
            "<blockquote>\n<p>   not code</p>\n</blockquote>",
            html);
    }

    // Issue #73: a quoted list is one block inside the quote: a single <blockquote> holds
    // the whole <ol>. The list no longer splits the quote line-by-line into separate
    // one-item quotes, so the renderer no longer cuts the quote border between items.
    // Issue #73 follow-up: quoted items are full sub-documents, so the indented bullet
    // nests as a <ul> inside item 2 instead of a sibling list inside the quote.
    [Fact]
    public void QuotedListIsOneBlock()
    {
        var input = "> 1. First item\n> 2. Second item\n>    - Nested bullet";
        var html = MarkdownConverter.ToHtml(input).Replace("\r\n", "\n");
        Assert.Equal(
            "<blockquote>\n" +
            "<ol>\n" +
            "<li>\n<p>First item</p>\n</li>\n" +
            "<li>\n<p>Second item</p>\n" +
            "<ul>\n<li>\n<p>Nested bullet</p>\n</li>\n</ul>\n" +
            "</li>\n" +
            "</ol></blockquote>",
            html);
    }

    // Issue #73: two genuinely separate quoted lists (separated by a blank line) render as
    // two blockquotes. The stream is distinguishable from one quoted list split over lines
    // (QuotedListIsOneBlock): the split emission produced identical streams for both shapes.
    [Fact]
    public void SeparateQuotedListsAreSeparateBlockquotes()
    {
        var input = "> 1. First item\n\n> 2. Second item";
        var html = MarkdownConverter.ToHtml(input).Replace("\r\n", "\n");
        Assert.Equal(
            "<blockquote>\n" +
            "<ol>\n" +
            "<li>\n<p>First item</p>\n</li>\n" +
            "</ol></blockquote>\n" +
            "<blockquote>\n" +
            "<ol>\n" +
            "<li value=\"2\">\n<p>Second item</p>\n</li>\n" +
            "</ol></blockquote>",
            html);
    }

    // Issue #73: a list marker line that carries the quote prefix interrupts the quoted
    // paragraph inside the quote (the paragraph closes, the list opens within the same
    // blockquote).
    [Fact]
    public void ListItemInterruptsQuotedParagraph()
    {
        var input = "> intro\n> 1. a\n> 2. b";
        var html = MarkdownConverter.ToHtml(input).Replace("\r\n", "\n");
        Assert.Equal(
            "<blockquote>\n" +
            "<p>intro</p>\n" +
            "<ol>\n" +
            "<li>\n<p>a</p>\n</li>\n" +
            "<li>\n<p>b</p>\n</li>\n" +
            "</ol></blockquote>",
            html);
    }

    // Issue #73: a heading line that carries the quote prefix stays inside the quote (the
    // prefix decides membership, never the remainder); the open quoted paragraph closes
    // before the heading.
    [Fact]
    public void HeadingContinuationLineStaysInQuote()
    {
        var input = "> foo\n> # bar";
        var html = MarkdownConverter.ToHtml(input).Replace("\r\n", "\n");
        Assert.Equal("<blockquote>\n<p>foo</p>\n<h1>bar</h1>\n</blockquote>", html);
    }

    // Issue #83: a table inside a blockquote renders as ONE table (one bordered region),
    // not one region per quoted line.
    [Fact]
    public void QuotedTableRendersAsOneTable()
    {
        var input = "> | A | B |\n> |---|---|\n> | 1 | 2 |";
        var html = MarkdownConverter.ToHtml(input).Replace("\r\n", "\n");
        Assert.Equal(
            "<blockquote>\n" +
            "<table>\n" +
            "<thead>\n" +
            "<tr><td style=\"text-align:left\"> A </td><td style=\"text-align:left\"> B </td></tr>\n" +
            "</thead>\n" +
            "<tbody>\n" +
            "<tr><td style=\"text-align:left\"> 1 </td><td style=\"text-align:left\"> 2 </td></tr>\n" +
            "</tbody>\n" +
            "</table>\n" +
            "</blockquote>",
            html);
    }

    [Fact]
    public void Example_252()
    {
        var input = "A paragraph\nwith two lines.\n\n    indented code\n\n> A block quote.";
        var html = MarkdownConverter.ToHtml(input).Replace("\r\n", "\n");
        Assert.Equal(
            "<p>A paragraph<br/>with two lines.</p>\n" +
            "<pre><code>indented code\n</code></pre>\n" +
            "<blockquote>\n<p>A block quote.</p>\n</blockquote>",
            html);
    }

}
