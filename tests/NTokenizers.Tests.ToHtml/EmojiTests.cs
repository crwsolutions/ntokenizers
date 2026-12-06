using NTokenizers.ToHtml;

namespace NTokenizers.Tests.ToHtml;

/// <summary>
/// Tests for emoji shortcode rendering in ToHtml (see issue #78): known shortcodes
/// resolve to the actual emoji character via <c>EmojiUnicode</c>; unknown names keep
/// the existing verbatim fallback.
/// </summary>
public class EmojiTests
{
    [Fact]
    public void KnownShortcodeRendersAsEmoji()
    {
        var input = "I :heart: code";
        var html = MarkdownConverter.ToHtml(input).Replace("\r\n", "\n");
        Assert.Equal("<p>I ❤️ code</p>", html);
    }

    [Fact]
    public void KnownShortcodeRendersAsEmojiInsideHeading()
    {
        var input = "# Hello :wave:";
        var html = MarkdownConverter.ToHtml(input).Replace("\r\n", "\n");
        Assert.Equal("<h1>Hello 👋</h1>", html);
    }

    [Fact]
    public void UnknownShortcodeRendersVerbatim()
    {
        var input = ":notarealshortcode:";
        var html = MarkdownConverter.ToHtml(input).Replace("\r\n", "\n");
        // Fallback unchanged: the bare name (colons consumed by the tokenizer) is written verbatim.
        Assert.Equal("<p>notarealshortcode</p>", html);
    }
}