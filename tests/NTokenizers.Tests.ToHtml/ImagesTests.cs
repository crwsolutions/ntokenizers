using NTokenizers.ToHtml;

namespace NTokenizers.Tests.ToHtml;

/// <summary>
/// CommonMark spec 0.31.2 compliance tests for Images.
/// Source: https://spec.commonmark.org/0.31.2/#images
/// Total examples: 22
/// </summary>
public class ImagesTests
{
    [Fact]
    public void Example_572()
    {
        var input = "![foo](/url \"title\")";
        var html = MarkdownConverter.ToHtml(input).Replace("\r\n", "\n");
        Assert.Equal("<p><img src=\"/url\" alt=\"foo\" title=\"title\" /></p>", html);
    }

    [Fact]
    public void Example_578()
    {
        var input = "![foo](train.jpg)";
        var html = MarkdownConverter.ToHtml(input).Replace("\r\n", "\n");
        Assert.Equal("<p><img src=\"train.jpg\" alt=\"foo\" /></p>", html);
    }

    [Fact]
    public void Example_579()
    {
        var input = "My ![foo bar](/path/to/train.jpg  \"title\"   )";
        var html = MarkdownConverter.ToHtml(input).Replace("\r\n", "\n");
        Assert.Equal("<p>My <img src=\"/path/to/train.jpg\" alt=\"foo bar\" title=\"title\" /></p>", html);
    }

    [Fact]
    public void Example_580()
    {
        var input = "![foo](<url>)";
        var html = MarkdownConverter.ToHtml(input).Replace("\r\n", "\n");
        Assert.Equal("<p><img src=\"url\" alt=\"foo\" /></p>", html);
    }

    [Fact]
    public void Example_581()
    {
        var input = "![](/url)";
        var html = MarkdownConverter.ToHtml(input).Replace("\r\n", "\n");
        Assert.Equal("<p><img src=\"/url\" /></p>", html);
    }

    [Fact]
    public void Example_592()
    {
        var input = "!\\[foo]\n\n[foo]: /url \"title\"";
        var html = MarkdownConverter.ToHtml(input).Replace("\r\n", "\n");
        Assert.Equal("<p>![foo]</p>\n<p>[foo]: /url &quot;title&quot;</p>", html);
    }

    [Fact]
    public void Example_593()
    {
        var input = "\\![foo]\n\n[foo]: /url \"title\"";
        var html = MarkdownConverter.ToHtml(input).Replace("\r\n", "\n");
        Assert.Equal("<p>![foo]</p>\n<p>[foo]: /url &quot;title&quot;</p>", html);
    }

    // --- Extension: =WIDTHxHEIGHT dimensions (markdown-it-imsize notation, issue #95) ---

    [Fact]
    public void ImageWithWidthOnlyDimension()
    {
        var input = "![alt](img.png =150x)";
        var html = MarkdownConverter.ToHtml(input).Replace("\r\n", "\n");
        Assert.Equal("<p><img src=\"img.png\" alt=\"alt\" width=\"150\" /></p>", html);
    }

    [Fact]
    public void ImageWithHeightOnlyDimension()
    {
        var input = "![alt](img.png =x150)";
        var html = MarkdownConverter.ToHtml(input).Replace("\r\n", "\n");
        Assert.Equal("<p><img src=\"img.png\" alt=\"alt\" height=\"150\" /></p>", html);
    }

    [Fact]
    public void ImageWithWidthAndHeightDimensionAndTitle()
    {
        var input = "![alt](img.png =150x150 \"My image\")";
        var html = MarkdownConverter.ToHtml(input).Replace("\r\n", "\n");
        Assert.Equal("<p><img src=\"img.png\" alt=\"alt\" width=\"150\" height=\"150\" title=\"My image\" /></p>", html);
    }

    [Fact]
    public void ImageWithMalformedDimensionRendersDestinationVerbatim()
    {
        // Malformed forms are destination content; the '=' is HTML-escaped like any URL.
        var input = "![alt](img.png =150xabc)";
        var html = MarkdownConverter.ToHtml(input).Replace("\r\n", "\n");
        Assert.Equal("<p><img src=\"img.png =150xabc\" alt=\"alt\" /></p>", html);
    }

    [Fact]
    public void ImageWithBracketedUrlKeepsDimensionsVerbatim()
    {
        var input = "![alt](<img.png =150x>)";
        var html = MarkdownConverter.ToHtml(input).Replace("\r\n", "\n");
        Assert.Equal("<p><img src=\"img.png%20=150x\" alt=\"alt\" /></p>", html);
    }

}
