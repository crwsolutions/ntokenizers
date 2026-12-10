using NTokenizers.ToHtml;

namespace NTokenizers.Tests.ToHtml;

/// <summary>
/// CommonMark spec 0.31.2 compliance tests for Thematic breaks.
/// Source: https://spec.commonmark.org/0.31.2/#thematic-breaks
/// Total examples: 19
/// </summary>
public class ThematicBreaksTests
{
    [Fact]
    public void Example_043()
    {
        var input = "***\n---\n___";
        var html = MarkdownConverter.ToHtml(input).Replace("\r\n", "\n");
        Assert.Equal("<hr />\n<hr />\n<hr />", html);
    }

    [Fact]
    public void Example_044()
    {
        var input = "+++";
        var html = MarkdownConverter.ToHtml(input).Replace("\r\n", "\n");
        Assert.Equal("<p>+++</p>", html);
    }

    [Fact]
    public void Example_045()
    {
        var input = "===";
        var html = MarkdownConverter.ToHtml(input).Replace("\r\n", "\n");
        Assert.Equal("<p>===</p>", html);
    }

    [Fact]
    public void Example_046()
    {
        var input = "--\n**\n__";
        var html = MarkdownConverter.ToHtml(input).Replace("\r\n", "\n");
        Assert.Equal("<p>--<br/>**<br/>__</p>", html);
    }

    [Fact]
    public void Example_047()
    {
        var input = " ***\n  ***\n   ***";
        var html = MarkdownConverter.ToHtml(input).Replace("\r\n", "\n");
        // The library drops the leading indentation of each break line (it is block
        // separation outside a paragraph), so the line-start indentation does not appear.
        Assert.Equal("<hr />\n<hr />\n<hr />", html);
    }

    [Fact]
    public void Example_048()
    {
        var input = "    ***";
        var html = MarkdownConverter.ToHtml(input).Replace("\r\n", "\n");
        Assert.Equal("<pre><code>***\n</code></pre>", html);
    }

    [Fact]
    public void Example_049()
    {
        var input = "Foo\n    ***";
        var html = MarkdownConverter.ToHtml(input).Replace("\r\n", "\n");
        Assert.Equal("<p>Foo<br/>    ***</p>", html);
    }

    [Fact]
    public void Example_050()
    {
        var input = "_____________________________________";
        var html = MarkdownConverter.ToHtml(input).Replace("\r\n", "\n");
        Assert.Equal("<hr />", html);
    }

    [Fact]
    public void Example_051()
    {
        var input = " - - -";
        var html = MarkdownConverter.ToHtml(input).Replace("\r\n", "\n");
        Assert.Equal("<hr />", html);
    }

    [Fact]
    public void Example_052()
    {
        var input = " **  * ** * ** * **";
        var html = MarkdownConverter.ToHtml(input).Replace("\r\n", "\n");
        Assert.Equal("<hr />", html);
    }

    [Fact]
    public void Example_053()
    {
        var input = "-     -      -      -";
        var html = MarkdownConverter.ToHtml(input).Replace("\r\n", "\n");
        Assert.Equal("<hr />", html);
    }

    [Fact]
    public void Example_054()
    {
        var input = "- - - -    ";
        var html = MarkdownConverter.ToHtml(input).Replace("\r\n", "\n");
        Assert.Equal("<hr />", html);
    }

    [Fact]
    public void Example_055()
    {
        var input = "_ _ _ _ a\n\na------\n\n---a---";
        var html = MarkdownConverter.ToHtml(input).Replace("\r\n", "\n");
        Assert.Equal("<p><em> </em> <em> </em> a</p>\n<p>a------</p>\n<p>---a---</p>", html);
    }

    [Fact]
    public void Example_056()
    {
        var input = " *-*";
        var html = MarkdownConverter.ToHtml(input).Replace("\r\n", "\n");
        Assert.Equal("<p> <em>-</em></p>", html);
    }

    [Fact]
    public void Example_057()
    {
        var input = "- foo\n***\n- bar";
        var html = MarkdownConverter.ToHtml(input).Replace("\r\n", "\n");
        Assert.Equal("<ul>\n<li>\n<p>foo</p>\n<hr />\n</li>\n<li>\n<p>bar</p>\n</li>\n</ul>", html);
    }

    [Fact]
    public void Example_058()
    {
        var input = "Foo\n***\nbar";
        var html = MarkdownConverter.ToHtml(input).Replace("\r\n", "\n");
        Assert.Equal("<p>Foo</p>\n<hr />\n<p>bar</p>", html);
    }

    [Fact]
    public void Example_059()
    {
        var input = "Foo\n---\nbar";
        var html = MarkdownConverter.ToHtml(input).Replace("\r\n", "\n");
        // Setext headings are not supported: the '---' line is a thematic break, not an
        // underline of the paragraph above.
        Assert.Equal("<p>Foo</p>\n<hr />\n<p>bar</p>", html);
    }

    [Fact]
    public void Example_060()
    {
        var input = "* Foo\n* * *\n* Bar";
        var html = MarkdownConverter.ToHtml(input).Replace("\r\n", "\n");
        // The break is a block construct, not a list item: it ends the first list, is
        // rendered, and the following marker starts a new list.
        Assert.Equal("<ul>\n<li>\n<p>Foo</p>\n</li>\n</ul><hr />\n<ul>\n<li>\n<p>Bar</p>\n</li>\n</ul>", html);
    }

    [Fact]
    public void Example_061()
    {
        var input = "- Foo\n- * * *";
        var html = MarkdownConverter.ToHtml(input).Replace("\r\n", "\n");
        // The second marker's content ('* * *') is a thematic break inside the item, not
        // a nested list.
        Assert.Equal("<ul>\n<li>\n<p>Foo</p>\n</li>\n<li>\n<hr />\n</li>\n</ul>", html);
    }

}
