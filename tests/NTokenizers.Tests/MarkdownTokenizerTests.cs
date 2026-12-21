using System.Text;
using NTokenizers.Markdown;
using NTokenizers.Markdown.Metadata;

namespace Markdown;

public class MarkdownTokenizerTests : MarkdownTokenizerTestBase
{
    private static (List<MarkdownToken> tokens, string text) Tokenize(string markdown)
    {
        var (tokens, text, _) = MarkdownTokenizerTestBase.Tokenize(markdown);
        return (tokens, text);
    }

    [Fact]
    public void TestPlainText()
    {
        var markdown = "Hello world";
        var (tokens, text) = Tokenize(markdown);
        // A plain line is a paragraph: PStart, text..., PEnd.
        Assert.Equal(4, tokens.Count);
        Assert.Equal(MarkdownTokenType.ParagraphBlockStart, tokens[0].TokenType);
        Assert.Equal(string.Empty, tokens[0].Value);
        Assert.Equal(MarkdownTokenType.Text, tokens[1].TokenType);
        Assert.Equal("Hello ", tokens[1].Value);
        Assert.Equal(MarkdownTokenType.Text, tokens[2].TokenType);
        Assert.Equal("world", tokens[2].Value);
        Assert.Equal(MarkdownTokenType.ParagraphBlockEnd, tokens[3].TokenType);
        Assert.Equal(string.Empty, tokens[3].Value);
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestParagraphSingleLine()
    {
        var markdown = "justtext";
        var (tokens, text) = Tokenize(markdown);
        // A single non-blank line is a paragraph block: PStart, text, PEnd.
        Assert.Equal(3, tokens.Count);
        Assert.Equal(MarkdownTokenType.ParagraphBlockStart, tokens[0].TokenType);
        Assert.Equal(string.Empty, tokens[0].Value);
        Assert.Null(tokens[0].Metadata);
        Assert.Equal(MarkdownTokenType.Text, tokens[1].TokenType);
        Assert.Equal("justtext", tokens[1].Value);
        Assert.Equal(MarkdownTokenType.ParagraphBlockEnd, tokens[2].TokenType);
        Assert.Equal(string.Empty, tokens[2].Value);
        Assert.Null(tokens[2].Metadata);
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestParagraphMultiLineSoftBreak()
    {
        var markdown = "foo\nbar";
        var (tokens, text) = Tokenize(markdown);
        // A multi-line paragraph is a single block: PStart, foo, soft break, bar, PEnd.
        Assert.Equal(5, tokens.Count);
        Assert.Equal(MarkdownTokenType.ParagraphBlockStart, tokens[0].TokenType);
        Assert.Equal(MarkdownTokenType.Text, tokens[1].TokenType);
        Assert.Equal("foo", tokens[1].Value);
        Assert.Equal(MarkdownTokenType.Text, tokens[2].TokenType);
        Assert.Equal("\n", tokens[2].Value); // soft line break
        Assert.Equal(MarkdownTokenType.Text, tokens[3].TokenType);
        Assert.Equal("bar", tokens[3].Value);
        Assert.Equal(MarkdownTokenType.ParagraphBlockEnd, tokens[4].TokenType);
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestTwoParagraphsSeparatedByBlankLine()
    {
        var markdown = "one\n\ntwo";
        var (tokens, text) = Tokenize(markdown);
        // Two paragraphs, each wrapped in its own PStart/PEnd (the blank line ends the first).
        // Both newlines survive as plain Text("\n") separators after the first PEnd: the
        // paragraph's closing newline and the blank line's own line ending. The newline count
        // is preserved (no normalization), so a console renderer printing Text tokens
        // reproduces the layout of the input.
        Assert.Equal(8, tokens.Count);
        Assert.Equal(MarkdownTokenType.ParagraphBlockStart, tokens[0].TokenType);
        Assert.Equal(MarkdownTokenType.Text, tokens[1].TokenType);
        Assert.Equal("one", tokens[1].Value);
        Assert.Equal(MarkdownTokenType.ParagraphBlockEnd, tokens[2].TokenType);
        Assert.Equal(MarkdownTokenType.Text, tokens[3].TokenType);
        Assert.Equal("\n", tokens[3].Value); // the paragraph's closing newline, after the PEnd
        Assert.Equal(MarkdownTokenType.Text, tokens[4].TokenType);
        Assert.Equal("\n", tokens[4].Value); // the blank line's own line ending
        Assert.Equal(MarkdownTokenType.ParagraphBlockStart, tokens[5].TokenType);
        Assert.Equal(MarkdownTokenType.Text, tokens[6].TokenType);
        Assert.Equal("two", tokens[6].Value);
        Assert.Equal(MarkdownTokenType.ParagraphBlockEnd, tokens[7].TokenType);
        Assert.Equal(markdown, text);
        Assert.Equal(markdown, TokenText(tokens));
    }

    [Fact]
    public void TestHeadingLevel1()
    {
        var markdown = "# Heading 1";
        var (tokens, text) = Tokenize(markdown);
        Assert.Equal(2, tokens.Count); // Heading token + inline text token
        Assert.Equal(MarkdownTokenType.Heading, tokens[0].TokenType);
        Assert.Equal(string.Empty, tokens[0].Value); // Value is empty when OnInlineToken is used
        Assert.NotNull(tokens[0].Metadata);
        Assert.IsType<HeadingMetadata>(tokens[0].Metadata);
        Assert.Equal(1, ((HeadingMetadata)tokens[0].Metadata!).Level);

        // Inline content
        Assert.Equal(MarkdownTokenType.Text, tokens[1].TokenType);
        Assert.Equal("Heading 1", tokens[1].Value);
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestHeadingLevel2()
    {
        var markdown = "## Heading 2";
        var (tokens, text) = Tokenize(markdown);
        Assert.Equal(2, tokens.Count); // Heading token + inline text token
        Assert.Equal(MarkdownTokenType.Heading, tokens[0].TokenType);
        Assert.Equal(string.Empty, tokens[0].Value); // Value is empty when OnInlineToken is used
        Assert.Equal(2, ((HeadingMetadata)tokens[0].Metadata!).Level);

        // Inline content
        Assert.Equal(MarkdownTokenType.Text, tokens[1].TokenType);
        Assert.Equal("Heading 2", tokens[1].Value);
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestHeadingLevel6()
    {
        var markdown = "###### Heading 6";
        var (tokens, text) = Tokenize(markdown);
        Assert.Equal(2, tokens.Count); // Heading token + inline text token
        Assert.Equal(MarkdownTokenType.Heading, tokens[0].TokenType);
        Assert.Equal(string.Empty, tokens[0].Value); // Value is empty when OnInlineToken is used
        Assert.Equal(6, ((HeadingMetadata)tokens[0].Metadata!).Level);

        // Inline content
        Assert.Equal(MarkdownTokenType.Text, tokens[1].TokenType);
        Assert.Equal("Heading 6", tokens[1].Value);
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestBoldText()
    {
        var markdown = "**bold text**";
        var (tokens, text) = Tokenize(markdown);
        // A line that starts with an inline construct is still a paragraph.
        Assert.Equal(3, tokens.Count);
        Assert.Equal(MarkdownTokenType.ParagraphBlockStart, tokens[0].TokenType);
        Assert.Equal(MarkdownTokenType.Bold, tokens[1].TokenType);
        Assert.Equal("bold text", tokens[1].Value);
        Assert.Equal(MarkdownTokenType.ParagraphBlockEnd, tokens[2].TokenType);
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestBoldAlternativeText()
    {
        var markdown = "__bold text__";
        var (tokens, text) = Tokenize(markdown);
        Assert.Equal(3, tokens.Count);
        Assert.Equal(MarkdownTokenType.ParagraphBlockStart, tokens[0].TokenType);
        Assert.Equal(MarkdownTokenType.Bold, tokens[1].TokenType);
        Assert.Equal("bold text", tokens[1].Value);
        Assert.Equal(MarkdownTokenType.ParagraphBlockEnd, tokens[2].TokenType);
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestItalicText()
    {
        var markdown = "*italic text*";
        var (tokens, text) = Tokenize(markdown);
        Assert.Equal(3, tokens.Count);
        Assert.Equal(MarkdownTokenType.ParagraphBlockStart, tokens[0].TokenType);
        Assert.Equal(MarkdownTokenType.Italic, tokens[1].TokenType);
        Assert.Equal("italic text", tokens[1].Value);
        Assert.Equal(MarkdownTokenType.ParagraphBlockEnd, tokens[2].TokenType);
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestItalicAlternativeText()
    {
        var markdown = "_italic text_";
        var (tokens, text) = Tokenize(markdown);
        Assert.Equal(3, tokens.Count);
        Assert.Equal(MarkdownTokenType.ParagraphBlockStart, tokens[0].TokenType);
        Assert.Equal(MarkdownTokenType.Italic, tokens[1].TokenType);
        Assert.Equal("italic text", tokens[1].Value);
        Assert.Equal(MarkdownTokenType.ParagraphBlockEnd, tokens[2].TokenType);
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestUnderscoreInsideWordDoesNotStartEmphasisOrConsumeFollowingBlockquote()
    {
        var markdown = "IQ3_S\n\n> Forfait";
        var (tokens, text) = Tokenize(markdown);

        Assert.Equal(markdown, text);
        Assert.Contains(tokens, token => token.TokenType == MarkdownTokenType.Text && token.Value == "IQ3_S");
        Assert.DoesNotContain(tokens, token => token.TokenType == MarkdownTokenType.Italic);
        Assert.Contains(tokens, token => token.TokenType == MarkdownTokenType.Blockquote);
    }

    [Theory]
    [InlineData("a_value_", null, "a_value_")]
    [InlineData("1_value_", null, "1_value_")]
    [InlineData("a__value__", null, "a__value__")]
    [InlineData("a___value___", null, "a___value___")]
    [InlineData("\\__value_", null, "__value_")]
    [InlineData("\\*_value_", "Italic", "*value")]
    [InlineData("\\~_value_", "Italic", "~value")]
    [InlineData("\\^_value_", "Italic", "^value")]
    [InlineData("\\*__value__", "Bold", "*value")]
    [InlineData("\\~___value___", "BoldItalic", "~value")]
    public void TestUnderscoreEmphasisDependsOnPrecedingCharacter(string markdown, string? expectedEmphasisType, string expectedText)
    {
        var (tokens, _) = Tokenize(markdown);

        Assert.Equal(expectedText, TokenText(tokens));
        var actualEmphasisType = tokens
            .SingleOrDefault(token => token.TokenType is MarkdownTokenType.Italic or MarkdownTokenType.Bold or MarkdownTokenType.BoldItalic)
            ?.TokenType.ToString();
        Assert.Equal(expectedEmphasisType, actualEmphasisType);
    }

    [Fact]
    public void TestBoldItalicText()
    {
        var markdown = "***bold italic text***";
        var (tokens, text) = Tokenize(markdown);
        Assert.Equal(3, tokens.Count);
        Assert.Equal(MarkdownTokenType.ParagraphBlockStart, tokens[0].TokenType);
        Assert.Equal(MarkdownTokenType.BoldItalic, tokens[1].TokenType);
        Assert.Equal("bold italic text", tokens[1].Value);
        Assert.Equal(MarkdownTokenType.ParagraphBlockEnd, tokens[2].TokenType);
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestBoldItalicAlternativeText()
    {
        var markdown = "___bold italic text___";
        var (tokens, text) = Tokenize(markdown);
        Assert.Equal(3, tokens.Count);
        Assert.Equal(MarkdownTokenType.ParagraphBlockStart, tokens[0].TokenType);
        Assert.Equal(MarkdownTokenType.BoldItalic, tokens[1].TokenType);
        Assert.Equal("bold italic text", tokens[1].Value);
        Assert.Equal(MarkdownTokenType.ParagraphBlockEnd, tokens[2].TokenType);
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestBoldItalicUnclosed()
    {
        var markdown = "***unclosed bold italic";
        var (tokens, text) = Tokenize(markdown);
        // An unmatched delimiter run consumes nothing, so the rest of the line goes through the
        // normal inline pipeline and is emitted word by word, like any other prose (the main
        // loop flushes the buffer at every space to keep the tokenizer streaming). The text is
        // the input either way; what changed is that the failed attempt no longer swallows the
        // remainder of the line into a single token - which is what kept the block boundary
        // after it out of the stream.
        Assert.Equal(5, tokens.Count);
        Assert.Equal(MarkdownTokenType.ParagraphBlockStart, tokens[0].TokenType);
        Assert.Equal(MarkdownTokenType.Text, tokens[1].TokenType);
        Assert.Equal("***unclosed ", tokens[1].Value);
        Assert.Equal(MarkdownTokenType.Text, tokens[2].TokenType);
        Assert.Equal("bold ", tokens[2].Value);
        Assert.Equal(MarkdownTokenType.Text, tokens[3].TokenType);
        Assert.Equal("italic", tokens[3].Value);
        Assert.Equal(MarkdownTokenType.ParagraphBlockEnd, tokens[4].TokenType);
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestMixedTextAndBoldItalic()
    {
        var markdown = "Some ***bold italic*** text here";
        var (tokens, text) = Tokenize(markdown);
        Assert.Equal(MarkdownTokenType.BoldItalic, tokens[2].TokenType);
        Assert.Equal("bold italic", tokens[2].Value);
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestLink()
    {
        var markdown = "[link text](http://example.com)";
        var (tokens, text) = Tokenize(markdown);
        Assert.Equal(3, tokens.Count);
        Assert.Equal(MarkdownTokenType.ParagraphBlockStart, tokens[0].TokenType);
        Assert.Equal(MarkdownTokenType.Link, tokens[1].TokenType);
        Assert.Equal("[link text](http://example.com)", tokens[1].Value);
        Assert.NotNull(tokens[1].Metadata);
        Assert.IsType<LinkMetadata>(tokens[1].Metadata);
        Assert.Equal("http://example.com", ((LinkMetadata)tokens[1].Metadata!).Url);
        Assert.Equal("link text", ((LinkMetadata)tokens[1].Metadata!).Text);
        Assert.Null(((LinkMetadata)tokens[1].Metadata!).Title);
        Assert.Equal(MarkdownTokenType.ParagraphBlockEnd, tokens[2].TokenType);
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestLinkWithTitle()
    {
        var markdown = "[link text](http://example.com \"This is the title\")";
        var (tokens, text) = Tokenize(markdown);
        Assert.Equal(3, tokens.Count);
        Assert.Equal(MarkdownTokenType.ParagraphBlockStart, tokens[0].TokenType);
        Assert.Equal(MarkdownTokenType.Link, tokens[1].TokenType);
        Assert.Equal("[link text](http://example.com \"This is the title\")", tokens[1].Value);
        Assert.NotNull(tokens[1].Metadata);
        Assert.IsType<LinkMetadata>(tokens[1].Metadata);
        Assert.Equal("http://example.com", ((LinkMetadata)tokens[1].Metadata!).Url);
        Assert.Equal("link text", ((LinkMetadata)tokens[1].Metadata!).Text);
        Assert.Equal("This is the title", ((LinkMetadata)tokens[1].Metadata!).Title);
        Assert.Equal(MarkdownTokenType.ParagraphBlockEnd, tokens[2].TokenType);
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestLinkWithSingleQuotedTitle()
    {
        var markdown = "[link text](http://example.com 'This is the title')";
        var (tokens, text) = Tokenize(markdown);
        Assert.Equal(3, tokens.Count);
        Assert.Equal(MarkdownTokenType.Link, tokens[1].TokenType);
        // The title roundtrips in the canonical double-quoted form
        Assert.Equal("[link text](http://example.com \"This is the title\")", tokens[1].Value);
        var metadata = (LinkMetadata)tokens[1].Metadata!;
        Assert.Equal("http://example.com", metadata.Url);
        Assert.Equal("This is the title", metadata.Title);
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestLinkWithParenthesizedTitle()
    {
        var markdown = "[link text](http://example.com (A (nested) title))";
        var (tokens, text) = Tokenize(markdown);
        Assert.Equal(3, tokens.Count);
        Assert.Equal(MarkdownTokenType.Link, tokens[1].TokenType);
        Assert.Equal("[link text](http://example.com \"A (nested) title\")", tokens[1].Value);
        var metadata = (LinkMetadata)tokens[1].Metadata!;
        Assert.Equal("http://example.com", metadata.Url);
        Assert.Equal("A (nested) title", metadata.Title);
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestLinkWithApostropheInUrl()
    {
        // An apostrophe inside the destination run (not preceded by whitespace) is
        // destination content, not a title delimiter
        var markdown = "[link text](http://example.com/it's)";
        var (tokens, text) = Tokenize(markdown);
        Assert.Equal(3, tokens.Count);
        Assert.Equal(MarkdownTokenType.Link, tokens[1].TokenType);
        Assert.Equal("[link text](http://example.com/it's)", tokens[1].Value);
        var metadata = (LinkMetadata)tokens[1].Metadata!;
        Assert.Equal("http://example.com/it's", metadata.Url);
        Assert.Null(metadata.Title);
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestLinkWithQuotedLookingDestination()
    {
        // A ' after leading whitespace opens no title: the destination must hold
        // non-whitespace content first, so 'title' is destination content
        var markdown = "[link text]( 'title')";
        var (tokens, text) = Tokenize(markdown);
        Assert.Equal(MarkdownTokenType.Link, tokens[1].TokenType);
        Assert.Equal("[link text]('title')", tokens[1].Value);
        var metadata = (LinkMetadata)tokens[1].Metadata!;
        Assert.Equal("'title'", metadata.Url);
        Assert.Null(metadata.Title);
    }

    [Fact]
    public void TestLinkWithEscapedQuoteInSingleQuotedTitle()
    {
        var markdown = "[link text](http://example.com 'it\\'s here')";
        var (tokens, text) = Tokenize(markdown);
        Assert.Equal(MarkdownTokenType.Link, tokens[1].TokenType);
        Assert.Equal("[link text](http://example.com \"it's here\")", tokens[1].Value);
        var metadata = (LinkMetadata)tokens[1].Metadata!;
        Assert.Equal("http://example.com", metadata.Url);
        Assert.Equal("it's here", metadata.Title);
    }

    [Fact]
    public void TestLinkWithEscapedParenInParenthesizedTitle()
    {
        var markdown = "[link text](http://example.com (a \\) b))";
        var (tokens, text) = Tokenize(markdown);
        Assert.Equal(MarkdownTokenType.Link, tokens[1].TokenType);
        Assert.Equal("[link text](http://example.com \"a ) b\")", tokens[1].Value);
        var metadata = (LinkMetadata)tokens[1].Metadata!;
        Assert.Equal("http://example.com", metadata.Url);
        Assert.Equal("a ) b", metadata.Title);
    }

    [Fact]
    public void TestLinkWithNewlineBeforeTitle()
    {
        // Whitespace before a title may include a line ending (the reader consumes it
        // inside the link, so no full-text roundtrip assertion here)
        var markdown = "[link text](http://example.com\n'single quoted')";
        var (tokens, text) = Tokenize(markdown);
        var link = tokens.First(t => t.TokenType == MarkdownTokenType.Link);
        var metadata = (LinkMetadata)link.Metadata!;
        Assert.Equal("http://example.com", metadata.Url);
        Assert.Equal("single quoted", metadata.Title);
        Assert.Equal("[link text](http://example.com \"single quoted\")", link.Value);
    }

    [Fact]
    public void TestLinkWithEmptyText()
    {
        var markdown = "[](http://example.com)";
        var (tokens, text) = Tokenize(markdown);
        Assert.Equal(3, tokens.Count);
        Assert.Equal(MarkdownTokenType.ParagraphBlockStart, tokens[0].TokenType);
        Assert.Equal(MarkdownTokenType.Link, tokens[1].TokenType);
        Assert.Equal("[](http://example.com)", tokens[1].Value);
        var metadata = (LinkMetadata)tokens[1].Metadata!;
        Assert.Equal("http://example.com", metadata.Url);
        Assert.Null(metadata.Text);
        Assert.Null(metadata.Title);
        Assert.Equal(MarkdownTokenType.ParagraphBlockEnd, tokens[2].TokenType);
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestLinkWithBracketedEmptyUrl()
    {
        var markdown = "[link](<>)";
        var (tokens, text) = Tokenize(markdown);
        Assert.Equal(3, tokens.Count);
        Assert.Equal(MarkdownTokenType.ParagraphBlockStart, tokens[0].TokenType);
        Assert.Equal(MarkdownTokenType.Link, tokens[1].TokenType);
        Assert.Equal("[link](<>)", tokens[1].Value);
        var metadata = (LinkMetadata)tokens[1].Metadata!;
        Assert.Equal("", metadata.Url);
        Assert.Equal("link", metadata.Text);
        Assert.Null(metadata.Title);
        Assert.True(metadata.IsBracketed);
        Assert.Equal(MarkdownTokenType.ParagraphBlockEnd, tokens[2].TokenType);
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestLinkWithBracketedUrl()
    {
        var markdown = "[link](</my uri>)";
        var (tokens, text) = Tokenize(markdown);
        Assert.Equal(3, tokens.Count);
        Assert.Equal(MarkdownTokenType.ParagraphBlockStart, tokens[0].TokenType);
        Assert.Equal(MarkdownTokenType.Link, tokens[1].TokenType);
        Assert.Equal("[link](</my uri>)", tokens[1].Value);
        var metadata = (LinkMetadata)tokens[1].Metadata!;
        Assert.Equal("/my uri", metadata.Url);
        Assert.Equal("link", metadata.Text);
        Assert.Null(metadata.Title);
        Assert.True(metadata.IsBracketed);
        Assert.Equal(MarkdownTokenType.ParagraphBlockEnd, tokens[2].TokenType);
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestImageWithBracketedUrl()
    {
        var markdown = "![alt text](<http://example.com/image.png>)";
        var (tokens, text) = Tokenize(markdown);
        Assert.Equal(3, tokens.Count);
        Assert.Equal(MarkdownTokenType.ParagraphBlockStart, tokens[0].TokenType);
        Assert.Equal(MarkdownTokenType.Image, tokens[1].TokenType);
        Assert.Equal("![alt text](<http://example.com/image.png>)", tokens[1].Value);
        var metadata = (LinkMetadata)tokens[1].Metadata!;
        Assert.Equal("http://example.com/image.png", metadata.Url);
        Assert.Equal("alt text", metadata.Text);
        Assert.Null(metadata.Title);
        Assert.True(metadata.IsBracketed);
        Assert.Equal(MarkdownTokenType.ParagraphBlockEnd, tokens[2].TokenType);
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestImage()
    {
        var markdown = "![alt text](http://example.com/image.png)";
        var (tokens, text) = Tokenize(markdown);
        Assert.Equal(3, tokens.Count);
        Assert.Equal(MarkdownTokenType.ParagraphBlockStart, tokens[0].TokenType);
        Assert.Equal(MarkdownTokenType.Image, tokens[1].TokenType);
        Assert.Equal("![alt text](http://example.com/image.png)", tokens[1].Value);
        Assert.NotNull(tokens[1].Metadata);
        Assert.IsType<LinkMetadata>(tokens[1].Metadata);
        Assert.Equal("http://example.com/image.png", ((LinkMetadata)tokens[1].Metadata!).Url);
        Assert.Equal("alt text", ((LinkMetadata)tokens[1].Metadata!).Text);
        Assert.Null(((LinkMetadata)tokens[1].Metadata!).Title);
        Assert.Equal(MarkdownTokenType.ParagraphBlockEnd, tokens[2].TokenType);
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestImageWithTitle()
    {
        var markdown = "![alt text](http://example.com/image.png \"Image title\")";
        var (tokens, text) = Tokenize(markdown);
        Assert.Equal(3, tokens.Count);
        Assert.Equal(MarkdownTokenType.ParagraphBlockStart, tokens[0].TokenType);
        Assert.Equal(MarkdownTokenType.Image, tokens[1].TokenType);
        Assert.Equal("![alt text](http://example.com/image.png \"Image title\")", tokens[1].Value);
        Assert.NotNull(tokens[1].Metadata);
        Assert.IsType<LinkMetadata>(tokens[1].Metadata);
        Assert.Equal("http://example.com/image.png", ((LinkMetadata)tokens[1].Metadata!).Url);
        Assert.Equal("alt text", ((LinkMetadata)tokens[1].Metadata!).Text);
        Assert.Equal("Image title", ((LinkMetadata)tokens[1].Metadata!).Title);
        Assert.Equal(MarkdownTokenType.ParagraphBlockEnd, tokens[2].TokenType);
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestImageWithSingleQuotedTitle()
    {
        var markdown = "![alt text](http://example.com/image.png 'Image title')";
        var (tokens, text) = Tokenize(markdown);
        Assert.Equal(3, tokens.Count);
        Assert.Equal(MarkdownTokenType.Image, tokens[1].TokenType);
        Assert.Equal("![alt text](http://example.com/image.png \"Image title\")", tokens[1].Value);
        var metadata = (LinkMetadata)tokens[1].Metadata!;
        Assert.Equal("http://example.com/image.png", metadata.Url);
        Assert.Equal("Image title", metadata.Title);
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestImageWithParenthesizedTitle()
    {
        var markdown = "![alt text](http://example.com/image.png (Image (nested) title))";
        var (tokens, text) = Tokenize(markdown);
        Assert.Equal(3, tokens.Count);
        Assert.Equal(MarkdownTokenType.Image, tokens[1].TokenType);
        Assert.Equal("![alt text](http://example.com/image.png \"Image (nested) title\")", tokens[1].Value);
        var metadata = (LinkMetadata)tokens[1].Metadata!;
        Assert.Equal("http://example.com/image.png", metadata.Url);
        Assert.Equal("Image (nested) title", metadata.Title);
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestImageWithEmptyText()
    {
        var markdown = "![](http://example.com/image.png)";
        var (tokens, text) = Tokenize(markdown);
        Assert.Equal(3, tokens.Count);
        Assert.Equal(MarkdownTokenType.ParagraphBlockStart, tokens[0].TokenType);
        Assert.Equal(MarkdownTokenType.Image, tokens[1].TokenType);
        Assert.Equal("![](http://example.com/image.png)", tokens[1].Value);
        Assert.NotNull(tokens[1].Metadata);
        Assert.IsType<LinkMetadata>(tokens[1].Metadata);
        Assert.Equal("http://example.com/image.png", ((LinkMetadata)tokens[1].Metadata!).Url);
        Assert.Null(((LinkMetadata)tokens[1].Metadata!).Text);
        Assert.Null(((LinkMetadata)tokens[1].Metadata!).Title);
        Assert.Equal(MarkdownTokenType.ParagraphBlockEnd, tokens[2].TokenType);
        Assert.Equal(markdown, text);
    }

    // --- Image dimensions (=WIDTHxHEIGHT, non-CommonMark extension) ---

    [Fact]
    public void TestImageWithWidthOnly()
    {
        var markdown = "![alt](img.png =150x)";
        var (tokens, text) = Tokenize(markdown);
        var image = Assert.Single(tokens, t => t.TokenType == MarkdownTokenType.Image);
        // The Value roundtrips the input: the dimension suffix stays in the source.
        Assert.Equal(markdown, image.Value);
        var metadata = (LinkMetadata)image.Metadata!;
        Assert.Equal("img.png", metadata.Url);
        Assert.Equal(150, metadata.Width);
        Assert.Null(metadata.Height);
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestImageWithHeightOnly()
    {
        var markdown = "![alt](img.png =x150)";
        var (tokens, text) = Tokenize(markdown);
        var image = Assert.Single(tokens, t => t.TokenType == MarkdownTokenType.Image);
        Assert.Equal(markdown, image.Value);
        var metadata = (LinkMetadata)image.Metadata!;
        Assert.Equal("img.png", metadata.Url);
        Assert.Null(metadata.Width);
        Assert.Equal(150, metadata.Height);
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestImageWithWidthAndHeight()
    {
        var markdown = "![alt](img.png =150x150)";
        var (tokens, text) = Tokenize(markdown);
        var image = Assert.Single(tokens, t => t.TokenType == MarkdownTokenType.Image);
        Assert.Equal(markdown, image.Value);
        var metadata = (LinkMetadata)image.Metadata!;
        Assert.Equal("img.png", metadata.Url);
        Assert.Equal(150, metadata.Width);
        Assert.Equal(150, metadata.Height);
        Assert.Equal(markdown, text);
    }

    [Theory]
    [InlineData("\"Image title\"")]
    [InlineData("'Image title'")]
    [InlineData("(Image title)")]
    public void TestImageWithDimensionsAndTitle(string titleDelimited)
    {
        // Dimensions come before the title and work with all three title delimiters.
        var markdown = $"![alt](img.png =150x150 {titleDelimited})";
        var (tokens, text) = Tokenize(markdown);
        var image = Assert.Single(tokens, t => t.TokenType == MarkdownTokenType.Image);
        // The dimension suffix roundtrips in the Value; the title delimiter is normalized
        // to double quotes, as for any titled image.
        Assert.Equal("![alt](img.png =150x150 \"Image title\")", image.Value);
        var metadata = (LinkMetadata)image.Metadata!;
        Assert.Equal("img.png", metadata.Url);
        Assert.Equal(150, metadata.Width);
        Assert.Equal(150, metadata.Height);
        Assert.Equal("Image title", metadata.Title);
        Assert.Equal(markdown, text);
    }

    [Theory]
    [InlineData("=x")]
    [InlineData("=150")]
    [InlineData("=150xabc")]
    [InlineData("=1.5x")]
    public void TestImageWithMalformedDimensionsFallsBackToDestination(string suffix)
    {
        var markdown = $"![alt](img.png {suffix})";
        var (tokens, text) = Tokenize(markdown);
        var image = Assert.Single(tokens, t => t.TokenType == MarkdownTokenType.Image);
        // Malformed forms are part of the destination, not dimensions.
        Assert.Equal($"![alt](img.png {suffix})", image.Value);
        var metadata = (LinkMetadata)image.Metadata!;
        Assert.Equal($"img.png {suffix}", metadata.Url);
        Assert.Null(metadata.Width);
        Assert.Null(metadata.Height);
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestImageDestinationWithEqualsSignIsNotDimensions()
    {
        // The suffix must be anchored at the end with whitespace before the '=': a
        // query-string URL containing '=' is unaffected, and so is '=' without whitespace.
        var markdown = "![alt](img.png?w=100)";
        var (tokens, text) = Tokenize(markdown);
        var image = Assert.Single(tokens, t => t.TokenType == MarkdownTokenType.Image);
        var metadata = (LinkMetadata)image.Metadata!;
        Assert.Equal("img.png?w=100", metadata.Url);
        Assert.Null(metadata.Width);
        Assert.Null(metadata.Height);
        Assert.Equal(markdown, text);

        var attached = "![alt](img.png=150x)";
        (tokens, text) = Tokenize(attached);
        image = Assert.Single(tokens, t => t.TokenType == MarkdownTokenType.Image);
        metadata = (LinkMetadata)image.Metadata!;
        Assert.Equal("img.png=150x", metadata.Url);
        Assert.Null(metadata.Width);
        Assert.Null(metadata.Height);
        Assert.Equal(attached, text);
    }

    [Fact]
    public void TestImageWithZeroDimensions()
    {
        // 0 is a valid dimension value, not a fallback marker.
        var markdown = "![alt](img.png =0x0)";
        var (tokens, text) = Tokenize(markdown);
        var image = Assert.Single(tokens, t => t.TokenType == MarkdownTokenType.Image);
        Assert.Equal(markdown, image.Value);
        var metadata = (LinkMetadata)image.Metadata!;
        Assert.Equal("img.png", metadata.Url);
        Assert.Equal(0, metadata.Width);
        Assert.Equal(0, metadata.Height);
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestImageWithBracketedUrlKeepsDimensionsVerbatim()
    {
        // Inside <...> the content stays the destination verbatim: no dimension parsing.
        var markdown = "![alt](<img.png =150x>)";
        var (tokens, text) = Tokenize(markdown);
        var image = Assert.Single(tokens, t => t.TokenType == MarkdownTokenType.Image);
        Assert.Equal(markdown, image.Value);
        var metadata = (LinkMetadata)image.Metadata!;
        Assert.Equal("img.png =150x", metadata.Url);
        Assert.True(metadata.IsBracketed);
        Assert.Null(metadata.Width);
        Assert.Null(metadata.Height);
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestLinkWithEqualsSuffixIsUnaffected()
    {
        // Links are unaffected: the same text is destination content, never dimensions.
        var markdown = "[text](img.png =150x)";
        var (tokens, text) = Tokenize(markdown);
        var link = Assert.Single(tokens, t => t.TokenType == MarkdownTokenType.Link);
        var metadata = (LinkMetadata)link.Metadata!;
        Assert.Equal("img.png =150x", metadata.Url);
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestReferenceStyleImagePassesThroughVerbatim()
    {
        var markdown = "![alt][ref-id]";
        var (tokens, text) = Tokenize(markdown);
        // Reference definitions are unsupported (they need whole-document buffering), so an
        // unresolved reference-style image must emit its raw source as plain Text - never a
        // mangled fragment - exactly like reference-style links.
        Assert.Equal(3, tokens.Count);
        Assert.Equal(MarkdownTokenType.ParagraphBlockStart, tokens[0].TokenType);
        Assert.Equal(MarkdownTokenType.Text, tokens[1].TokenType);
        Assert.Equal("![alt][ref-id]", tokens[1].Value);
        Assert.Equal(MarkdownTokenType.ParagraphBlockEnd, tokens[2].TokenType);
        Assert.DoesNotContain(tokens, t => t.TokenType == MarkdownTokenType.Image);
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestReferenceStyleImageCollapsedFormPassesThroughVerbatim()
    {
        var markdown = "![alt][]";
        var (tokens, text) = Tokenize(markdown);
        Assert.Equal(3, tokens.Count);
        Assert.Equal(MarkdownTokenType.ParagraphBlockStart, tokens[0].TokenType);
        Assert.Equal(MarkdownTokenType.Text, tokens[1].TokenType);
        Assert.Equal("![alt][]", tokens[1].Value);
        Assert.Equal(MarkdownTokenType.ParagraphBlockEnd, tokens[2].TokenType);
        Assert.DoesNotContain(tokens, t => t.TokenType == MarkdownTokenType.Image);
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestReferenceStyleImageShortcutFormPassesThroughVerbatim()
    {
        var markdown = "![alt]";
        var (tokens, text) = Tokenize(markdown);
        Assert.Equal(3, tokens.Count);
        Assert.Equal(MarkdownTokenType.ParagraphBlockStart, tokens[0].TokenType);
        Assert.Equal(MarkdownTokenType.Text, tokens[1].TokenType);
        Assert.Equal("![alt]", tokens[1].Value);
        Assert.Equal(MarkdownTokenType.ParagraphBlockEnd, tokens[2].TokenType);
        Assert.DoesNotContain(tokens, t => t.TokenType == MarkdownTokenType.Image);
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestReferenceStyleLinkPassesThroughVerbatim()
    {
        // Regression test: reference-style links already passed through verbatim; they must
        // keep doing so while reference-style images are fixed.
        var markdown = "[text][ref-id]";
        var (tokens, text) = Tokenize(markdown);
        Assert.Equal(3, tokens.Count);
        Assert.Equal(MarkdownTokenType.ParagraphBlockStart, tokens[0].TokenType);
        Assert.Equal(MarkdownTokenType.Text, tokens[1].TokenType);
        Assert.Equal("[text][ref-id]", tokens[1].Value);
        Assert.Equal(MarkdownTokenType.ParagraphBlockEnd, tokens[2].TokenType);
        Assert.DoesNotContain(tokens, t => t.TokenType == MarkdownTokenType.Link);
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestReferenceStyleImageInMultiLineParagraph()
    {
        var markdown = "Intro line\nwith ![alt][ref-id] inside.\nAnd ![other][] too.";
        var (tokens, text) = Tokenize(markdown);
        // Every reference-style image keeps its full source across paragraph lines; the
        // soft line breaks are preserved as Text("\n") tokens like any paragraph.
        Assert.DoesNotContain(tokens, t => t.TokenType == MarkdownTokenType.Image);
        Assert.Contains(tokens, t => t.TokenType == MarkdownTokenType.Text && t.Value == "\n");
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestReferenceStyleImageNextToInlineImage()
    {
        var markdown = "See ![alt][ref-id] and ![alt](img.png) here.";
        var (tokens, text) = Tokenize(markdown);
        // The reference-style image passes through as text while the real inline image on
        // the same line still parses as an Image token.
        Assert.Contains(tokens, t => t.TokenType == MarkdownTokenType.Text && t.Value == "![alt][ref-id] ");
        var image = Assert.Single(tokens, t => t.TokenType == MarkdownTokenType.Image);
        Assert.Equal("![alt](img.png)", image.Value);
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestBlockquote()
    {
        var markdown = "> quoted text";
        var (tokens, text) = Tokenize(markdown);
        // The blockquote streams its content as a full markdown sub-document:
        // a Blockquote token followed by a paragraph (PStart, text, PEnd) for the quoted line.
        Assert.Equal(5, tokens.Count);
        Assert.Equal(MarkdownTokenType.Blockquote, tokens[0].TokenType);
        Assert.Equal(string.Empty, tokens[0].Value); // Value is empty when OnInlineToken is used

        // Inline content (a single-line paragraph)
        Assert.Equal(MarkdownTokenType.ParagraphBlockStart, tokens[1].TokenType);
        Assert.Equal(MarkdownTokenType.Text, tokens[2].TokenType);
        Assert.Equal("quoted ", tokens[2].Value);
        Assert.Equal(MarkdownTokenType.Text, tokens[3].TokenType);
        Assert.Equal("text", tokens[3].Value);
        Assert.Equal(MarkdownTokenType.ParagraphBlockEnd, tokens[4].TokenType);
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestHorizontalRuleDash()
    {
        var markdown = "---";
        var (tokens, text) = Tokenize(markdown);
        Assert.Single(tokens);
        Assert.Equal(MarkdownTokenType.HorizontalRule, tokens[0].TokenType);
        Assert.Equal("---", tokens[0].Value);
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestHorizontalRuleAsterisk()
    {
        var markdown = "***";
        var (tokens, text) = Tokenize(markdown);
        Assert.Single(tokens);
        Assert.Equal(MarkdownTokenType.HorizontalRule, tokens[0].TokenType);
        Assert.Equal("***", tokens[0].Value);
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestHorizontalRuleDashLf()
    {
        var markdown = "---\n";
        var (tokens, text) = Tokenize(markdown);
        // The thematic break's line characters are decoration; its line ending is block
        // separation and is emitted as a Text("\n") token.
        Assert.Equal(2, tokens.Count);
        Assert.Equal(MarkdownTokenType.HorizontalRule, tokens[0].TokenType);
        Assert.Equal("---", tokens[0].Value);
        Assert.Equal(MarkdownTokenType.Text, tokens[1].TokenType);
        Assert.Equal("\n", tokens[1].Value);
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestHorizontalRuleAsteriskLf()
    {
        var markdown = "***\n";
        var (tokens, text) = Tokenize(markdown);
        // The thematic break's line characters are decoration; its line ending is block
        // separation and is emitted as a Text("\n") token.
        Assert.Equal(2, tokens.Count);
        Assert.Equal(MarkdownTokenType.HorizontalRule, tokens[0].TokenType);
        Assert.Equal("***", tokens[0].Value);
        Assert.Equal(MarkdownTokenType.Text, tokens[1].TokenType);
        Assert.Equal("\n", tokens[1].Value);
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestHorizontalRuleDashCrLf()
    {
        var markdown = "---\r\n";
        var (tokens, text) = Tokenize(markdown);
        // The thematic break's line ending is separation; CRLF normalizes to
        // a single \n in the stream.
        Assert.Equal(2, tokens.Count);
        Assert.Equal(MarkdownTokenType.HorizontalRule, tokens[0].TokenType);
        Assert.Equal("---", tokens[0].Value);
        Assert.Equal(MarkdownTokenType.Text, tokens[1].TokenType);
        Assert.Equal("\n", tokens[1].Value);
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestHorizontalRuleAsteriskCrLf()
    {
        var markdown = "***\r\n";
        var (tokens, text) = Tokenize(markdown);
        // The thematic break's line ending is separation; CRLF normalizes to
        // a single \n in the stream.
        Assert.Equal(2, tokens.Count);
        Assert.Equal(MarkdownTokenType.HorizontalRule, tokens[0].TokenType);
        Assert.Equal("***", tokens[0].Value);
        Assert.Equal(MarkdownTokenType.Text, tokens[1].TokenType);
        Assert.Equal("\n", tokens[1].Value);
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestEmoji()
    {
        var markdown = ":smile:";
        var (tokens, text) = Tokenize(markdown);
        Assert.Equal(3, tokens.Count);
        Assert.Equal(MarkdownTokenType.ParagraphBlockStart, tokens[0].TokenType);
        Assert.Equal(MarkdownTokenType.Emoji, tokens[1].TokenType);
        Assert.Equal("smile", tokens[1].Value);
        Assert.NotNull(tokens[1].Metadata);
        Assert.IsType<EmojiMetadata>(tokens[1].Metadata);
        Assert.Equal("smile", ((EmojiMetadata)tokens[1].Metadata!).Name);
        Assert.Equal(MarkdownTokenType.ParagraphBlockEnd, tokens[2].TokenType);
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestSubscript()
    {
        var markdown = "~sub~";
        var (tokens, text) = Tokenize(markdown);
        Assert.Equal(3, tokens.Count);
        Assert.Equal(MarkdownTokenType.ParagraphBlockStart, tokens[0].TokenType);
        Assert.Equal(MarkdownTokenType.Subscript, tokens[1].TokenType);
        Assert.Equal("sub", tokens[1].Value);
        Assert.Equal(MarkdownTokenType.ParagraphBlockEnd, tokens[2].TokenType);
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestSuperscript()
    {
        var markdown = "^sup^";
        var (tokens, text) = Tokenize(markdown);
        Assert.Equal(3, tokens.Count);
        Assert.Equal(MarkdownTokenType.ParagraphBlockStart, tokens[0].TokenType);
        Assert.Equal(MarkdownTokenType.Superscript, tokens[1].TokenType);
        Assert.Equal("sup", tokens[1].Value);
        Assert.Equal(MarkdownTokenType.ParagraphBlockEnd, tokens[2].TokenType);
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestInsertedText()
    {
        var markdown = "++inserted++";
        var (tokens, text) = Tokenize(markdown);
        Assert.Equal(3, tokens.Count);
        Assert.Equal(MarkdownTokenType.ParagraphBlockStart, tokens[0].TokenType);
        Assert.Equal(MarkdownTokenType.InsertedText, tokens[1].TokenType);
        Assert.Equal("inserted", tokens[1].Value);
        Assert.Equal(MarkdownTokenType.ParagraphBlockEnd, tokens[2].TokenType);
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestMarkedText()
    {
        var markdown = "==marked==";
        var (tokens, text) = Tokenize(markdown);
        Assert.Equal(3, tokens.Count);
        Assert.Equal(MarkdownTokenType.ParagraphBlockStart, tokens[0].TokenType);
        Assert.Equal(MarkdownTokenType.MarkedText, tokens[1].TokenType);
        Assert.Equal("marked", tokens[1].Value);
        Assert.Equal(MarkdownTokenType.ParagraphBlockEnd, tokens[2].TokenType);
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestStrikethrough()
    {
        var markdown = "~~deleted~~";
        var (tokens, text) = Tokenize(markdown);
        Assert.Equal(3, tokens.Count);
        Assert.Equal(MarkdownTokenType.ParagraphBlockStart, tokens[0].TokenType);
        Assert.Equal(MarkdownTokenType.Strikethrough, tokens[1].TokenType);
        Assert.Equal("deleted", tokens[1].Value);
        Assert.Equal(MarkdownTokenType.ParagraphBlockEnd, tokens[2].TokenType);
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestStrikethroughWithTextBeforeAndAfter()
    {
        var markdown = "Some ~~deleted~~ text";
        var (tokens, text) = Tokenize(markdown);
        // ParagraphStart, Text("Some "), Strikethrough("deleted"), Text(" text"), ParagraphEnd
        Assert.Equal(5, tokens.Count);
        Assert.Equal(MarkdownTokenType.ParagraphBlockStart, tokens[0].TokenType);
        Assert.Equal(MarkdownTokenType.Text, tokens[1].TokenType);
        Assert.Equal("Some ", tokens[1].Value);
        Assert.Equal(MarkdownTokenType.Strikethrough, tokens[2].TokenType);
        Assert.Equal("deleted", tokens[2].Value);
        Assert.Equal(MarkdownTokenType.Text, tokens[3].TokenType);
        Assert.Equal(" text", tokens[3].Value);
        Assert.Equal(MarkdownTokenType.ParagraphBlockEnd, tokens[4].TokenType);
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestStrikethroughWithBoldInside()
    {
        var markdown = "~~bold and **bold** text~~";
        var (tokens, text) = Tokenize(markdown);
        Assert.Contains(tokens, t => t.TokenType == MarkdownTokenType.Strikethrough);
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestTypographicReplacements()
    {
        var markdown = "(c) (C) (r) (R) (tm) (TM) (p) (P) +-";
        var (tokens, text) = Tokenize(markdown);
        // Every mapping from issue #75 produces a TypographicReplacement token whose value
        // is the replacement character; the spaces between them stay plain Text.
        var replacements = tokens.Where(t => t.TokenType == MarkdownTokenType.TypographicReplacement)
            .Select(t => t.Value)
            .ToArray();
        Assert.Equal(["©", "©", "®", "®", "™", "™", "§", "§", "±"], replacements);
    }

    [Fact]
    public void TestTypographicReplacementInText()
    {
        var markdown = "Copyright (c) 2026";
        var (tokens, text) = Tokenize(markdown);
        // ParagraphStart, Text("Copyright "), TypographicReplacement("©"), Text(" 2026"), ParagraphEnd
        Assert.Equal(5, tokens.Count);
        Assert.Equal(MarkdownTokenType.ParagraphBlockStart, tokens[0].TokenType);
        Assert.Equal(MarkdownTokenType.Text, tokens[1].TokenType);
        Assert.Equal("Copyright ", tokens[1].Value);
        Assert.Equal(MarkdownTokenType.TypographicReplacement, tokens[2].TokenType);
        Assert.Equal("©", tokens[2].Value);
        Assert.Equal(MarkdownTokenType.Text, tokens[3].TokenType);
        Assert.Equal(" 2026", tokens[3].Value);
        Assert.Equal(MarkdownTokenType.ParagraphBlockEnd, tokens[4].TokenType);
    }

    [Fact]
    public void TestTypographicReplacementPlusMinus()
    {
        var markdown = "+-30 degrees";
        var (tokens, text) = Tokenize(markdown);
        // ParagraphStart, TypographicReplacement("±"), the remaining text, ParagraphEnd.
        // (The prose after the replacement splits into Text tokens the same way plain
        // prose does; the assertion is on the replacement itself.)
        Assert.Equal(MarkdownTokenType.ParagraphBlockStart, tokens[0].TokenType);
        Assert.Equal(MarkdownTokenType.TypographicReplacement, tokens[1].TokenType);
        Assert.Equal("±", tokens[1].Value);
        Assert.Equal(MarkdownTokenType.ParagraphBlockEnd, tokens[^1].TokenType);
        Assert.Equal("+-30 degrees", text);
    }

    [Fact]
    public void TestTypographicReplacementUnknownSequencesStayLiteral()
    {
        var markdown = "(x) (Tm) (tm +x";
        var (tokens, text) = Tokenize(markdown);
        // Only the documented sequences are replaced; unknown ones stay plain Text.
        Assert.DoesNotContain(tokens, t => t.TokenType == MarkdownTokenType.TypographicReplacement);
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestTypographicReplacementInHeading()
    {
        var markdown = "# ACME (tm)";
        var (tokens, text) = Tokenize(markdown);
        Assert.Equal(MarkdownTokenType.Heading, tokens[0].TokenType);
        Assert.Contains(tokens, t => t.TokenType == MarkdownTokenType.TypographicReplacement && t.Value == "™");
    }

    [Fact]
    public void TestTypographicReplacementNotInsideInlineCode()
    {
        var markdown = "``(c)``";
        var (tokens, text) = Tokenize(markdown);
        // Code span content is raw: the sequence is not replaced.
        Assert.Equal(3, tokens.Count);
        Assert.Equal(MarkdownTokenType.ParagraphBlockStart, tokens[0].TokenType);
        Assert.Equal(MarkdownTokenType.CodeInline, tokens[1].TokenType);
        Assert.Equal("(c)", tokens[1].Value);
        Assert.Equal(MarkdownTokenType.ParagraphBlockEnd, tokens[2].TokenType);
    }

    [Fact]
    public void TestTypographicReplacementNotInsideCodeBlock()
    {
        var markdown = "```\n(c) 2026\n```";
        var (tokens, text) = Tokenize(markdown);
        // Fenced code block content is not markdown: the sequence is not replaced.
        Assert.Single(tokens);
        Assert.Equal(MarkdownTokenType.CodeBlock, tokens[0].TokenType);
        Assert.DoesNotContain(tokens, t => t.TokenType == MarkdownTokenType.TypographicReplacement);
    }

    [Fact]
    public void TestHtmlTag()
    {
        var markdown = "<div>";
        var (tokens, text) = Tokenize(markdown);
        // A line that starts with an inline HTML tag is a paragraph.
        Assert.Equal(3, tokens.Count);
        Assert.Equal(MarkdownTokenType.ParagraphBlockStart, tokens[0].TokenType);
        Assert.Equal(MarkdownTokenType.HtmlTag, tokens[1].TokenType);
        Assert.Equal("<div>", tokens[1].Value);
        Assert.Equal(MarkdownTokenType.ParagraphBlockEnd, tokens[2].TokenType);
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestHtmlClosingTag()
    {
        var markdown = "</div>";
        var (tokens, text) = Tokenize(markdown);
        Assert.Equal(3, tokens.Count);
        Assert.Equal(MarkdownTokenType.ParagraphBlockStart, tokens[0].TokenType);
        Assert.Equal(MarkdownTokenType.HtmlTag, tokens[1].TokenType);
        Assert.Equal("</div>", tokens[1].Value);
        Assert.Equal(MarkdownTokenType.ParagraphBlockEnd, tokens[2].TokenType);
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestCustomContainer()
    {
        var markdown = "::: warning";
        var (tokens, text) = Tokenize(markdown);
        // An opening line with no content: the container token carries the name in its
        // value and in its metadata; the content sub-document runs to end of stream
        // without emitting anything.
        Assert.Single(tokens);
        Assert.Equal(MarkdownTokenType.CustomContainer, tokens[0].TokenType);
        Assert.Equal("warning", tokens[0].Value);
        Assert.IsType<CustomContainerMetadata>(tokens[0].Metadata);
        Assert.Equal("warning", ((CustomContainerMetadata)tokens[0].Metadata!).Name);
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestCustomContainerWithContent()
    {
        var markdown = "::: warning\nCareful!\n:::";
        var (tokens, text) = Tokenize(markdown);
        // The container token, the opening fence's line ending (separation before the
        // content starts), the content as a full markdown sub-document, and the content
        // line's own ending (flushed when the container ends); the closing fence emits no
        // token and has no ending at end of stream.
        Assert.Equal(6, tokens.Count);
        Assert.Equal(MarkdownTokenType.CustomContainer, tokens[0].TokenType);
        Assert.Equal("warning", tokens[0].Value);
        Assert.Equal(MarkdownTokenType.Text, tokens[1].TokenType);
        Assert.Equal("\n", tokens[1].Value); // the opening fence's ending
        Assert.Equal(MarkdownTokenType.ParagraphBlockStart, tokens[2].TokenType);
        Assert.Equal(MarkdownTokenType.Text, tokens[3].TokenType);
        Assert.Equal("Careful!", tokens[3].Value);
        Assert.Equal(MarkdownTokenType.ParagraphBlockEnd, tokens[4].TokenType);
        Assert.Equal(MarkdownTokenType.Text, tokens[5].TokenType);
        Assert.Equal("\n", tokens[5].Value); // the content line's ending
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestCustomContainerNested()
    {
        var markdown = "::: outer\n::: inner\nx\n:::\ny\n:::";
        var (tokens, text) = Tokenize(markdown);
        // Nesting: every line ending is separation - both opening fences',
        // the content lines', the inner closing fence's (owned by the outer sub-document)
        // and the outer closing fence's ending is absent (end of stream).
        Assert.Equal(13, tokens.Count);
        Assert.Equal(MarkdownTokenType.CustomContainer, tokens[0].TokenType);
        Assert.Equal("outer", tokens[0].Value);
        Assert.Equal(MarkdownTokenType.Text, tokens[1].TokenType);
        Assert.Equal("\n", tokens[1].Value); // the outer opening fence's ending
        Assert.Equal(MarkdownTokenType.CustomContainer, tokens[2].TokenType);
        Assert.Equal("inner", tokens[2].Value);
        Assert.Equal(MarkdownTokenType.Text, tokens[3].TokenType);
        Assert.Equal("\n", tokens[3].Value); // the inner opening fence's ending
        Assert.Equal(MarkdownTokenType.ParagraphBlockStart, tokens[4].TokenType);
        Assert.Equal(MarkdownTokenType.Text, tokens[5].TokenType);
        Assert.Equal("x", tokens[5].Value);
        Assert.Equal(MarkdownTokenType.ParagraphBlockEnd, tokens[6].TokenType);
        Assert.Equal(MarkdownTokenType.Text, tokens[7].TokenType);
        Assert.Equal("\n", tokens[7].Value); // x's ending (inner sub-document flush)
        Assert.Equal(MarkdownTokenType.Text, tokens[8].TokenType);
        Assert.Equal("\n", tokens[8].Value); // the inner closing fence's ending
        Assert.Equal(MarkdownTokenType.ParagraphBlockStart, tokens[9].TokenType);
        Assert.Equal(MarkdownTokenType.Text, tokens[10].TokenType);
        Assert.Equal("y", tokens[10].Value);
        Assert.Equal(MarkdownTokenType.ParagraphBlockEnd, tokens[11].TokenType);
        Assert.Equal(MarkdownTokenType.Text, tokens[12].TokenType);
        Assert.Equal("\n", tokens[12].Value); // y's ending (outer sub-document flush)
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestCustomContainerUnclosed()
    {
        var markdown = "::: note\nhello";
        var (tokens, text) = Tokenize(markdown);
        // An unclosed container runs to end of stream; the opening fence's ending is
        // separation, the content line has no ending at end of stream.
        Assert.Equal(5, tokens.Count);
        Assert.Equal(MarkdownTokenType.CustomContainer, tokens[0].TokenType);
        Assert.Equal("note", tokens[0].Value);
        Assert.Equal(MarkdownTokenType.Text, tokens[1].TokenType);
        Assert.Equal("\n", tokens[1].Value); // the opening fence's ending
        Assert.Equal(MarkdownTokenType.ParagraphBlockStart, tokens[2].TokenType);
        Assert.Equal(MarkdownTokenType.Text, tokens[3].TokenType);
        Assert.Equal("hello", tokens[3].Value);
        Assert.Equal(MarkdownTokenType.ParagraphBlockEnd, tokens[4].TokenType);
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestCustomContainerBareFenceIsText()
    {
        var markdown = ":::\nhello";
        var (tokens, text) = Tokenize(markdown);
        // A bare ::: with no container open at this level never opens one (only a named
        // line opens): the stray fence renders as literal text.
        Assert.DoesNotContain(tokens, t => t.TokenType == MarkdownTokenType.CustomContainer);
        Assert.Equal(MarkdownTokenType.ParagraphBlockStart, tokens[0].TokenType);
        Assert.Equal(MarkdownTokenType.Text, tokens[1].TokenType);
        Assert.Equal(":::", tokens[1].Value);
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestCustomContainerInterruptsParagraph()
    {
        var markdown = "para\n::: note\ninside\n:::";
        var (tokens, text) = Tokenize(markdown);
        // The container is a block construct: the open paragraph is closed (its held soft
        // break flushed after the PEnd) before the container token is emitted; the opening
        // fence's ending is separation, and the content line's ending is flushed when the
        // container ends at end of stream.
        Assert.Equal(10, tokens.Count);
        Assert.Equal(MarkdownTokenType.ParagraphBlockStart, tokens[0].TokenType);
        Assert.Equal(MarkdownTokenType.Text, tokens[1].TokenType);
        Assert.Equal("para", tokens[1].Value);
        Assert.Equal(MarkdownTokenType.ParagraphBlockEnd, tokens[2].TokenType);
        Assert.Equal(MarkdownTokenType.Text, tokens[3].TokenType);
        Assert.Equal("\n", tokens[3].Value);
        Assert.Equal(MarkdownTokenType.CustomContainer, tokens[4].TokenType);
        Assert.Equal("note", tokens[4].Value);
        Assert.Equal(MarkdownTokenType.Text, tokens[5].TokenType);
        Assert.Equal("\n", tokens[5].Value); // the opening fence's ending
        Assert.Equal(MarkdownTokenType.ParagraphBlockStart, tokens[6].TokenType);
        Assert.Equal(MarkdownTokenType.Text, tokens[7].TokenType);
        Assert.Equal("inside", tokens[7].Value);
        Assert.Equal(MarkdownTokenType.ParagraphBlockEnd, tokens[8].TokenType);
        Assert.Equal(MarkdownTokenType.Text, tokens[9].TokenType);
        Assert.Equal("\n", tokens[9].Value); // the content line's ending
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestCustomContainerMultiLineContent()
    {
        var markdown = "::: note\n# Title\none\ntwo\n:::\nafter";
        var (tokens, text) = Tokenize(markdown);
        // A complex container: a heading and a two-line paragraph inside, content after
        // the container outside. Every line ending is separation: the opening fence's, the
        // heading's, the paragraph soft break, the paragraph's closing break (flushed when
        // the container ends), and the closing fence's.
        Assert.Equal(15, tokens.Count);
        Assert.Equal(MarkdownTokenType.CustomContainer, tokens[0].TokenType);
        Assert.Equal("note", tokens[0].Value);
        Assert.Equal(MarkdownTokenType.Text, tokens[1].TokenType);
        Assert.Equal("\n", tokens[1].Value); // the opening fence's ending
        Assert.Equal(MarkdownTokenType.Heading, tokens[2].TokenType);
        Assert.Equal(MarkdownTokenType.Text, tokens[3].TokenType);
        Assert.Equal("Title", tokens[3].Value);
        Assert.Equal(MarkdownTokenType.Text, tokens[4].TokenType);
        Assert.Equal("\n", tokens[4].Value); // the heading's ending
        Assert.Equal(MarkdownTokenType.ParagraphBlockStart, tokens[5].TokenType);
        Assert.Equal(MarkdownTokenType.Text, tokens[6].TokenType);
        Assert.Equal("one", tokens[6].Value);
        Assert.Equal(MarkdownTokenType.Text, tokens[7].TokenType);
        Assert.Equal("\n", tokens[7].Value); // soft line break
        Assert.Equal(MarkdownTokenType.Text, tokens[8].TokenType);
        Assert.Equal("two", tokens[8].Value);
        Assert.Equal(MarkdownTokenType.ParagraphBlockEnd, tokens[9].TokenType);
        Assert.Equal(MarkdownTokenType.Text, tokens[10].TokenType);
        Assert.Equal("\n", tokens[10].Value); // the paragraph's closing break
        Assert.Equal(MarkdownTokenType.Text, tokens[11].TokenType);
        Assert.Equal("\n", tokens[11].Value); // the closing fence's ending
        Assert.Equal(MarkdownTokenType.ParagraphBlockStart, tokens[12].TokenType);
        Assert.Equal(MarkdownTokenType.Text, tokens[13].TokenType);
        Assert.Equal("after", tokens[13].Value);
        Assert.Equal(MarkdownTokenType.ParagraphBlockEnd, tokens[14].TokenType);
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestCustomContainerCrLfIsFaithful()
    {
        var markdown = "::: note\r\nhello\r\n:::\r\nafter";
        var (tokens, text) = Tokenize(markdown);
        // CRLF input: the token stream is the same as for LF - CRLF normalizes to a single
        // \n - and the faithful text (the captured stream) is untouched.
        Assert.Equal(10, tokens.Count);
        Assert.Equal(MarkdownTokenType.CustomContainer, tokens[0].TokenType);
        Assert.Equal(MarkdownTokenType.Text, tokens[1].TokenType);
        Assert.Equal("\n", tokens[1].Value); // the opening fence's ending
        Assert.Equal(MarkdownTokenType.ParagraphBlockStart, tokens[2].TokenType);
        Assert.Equal(MarkdownTokenType.Text, tokens[3].TokenType);
        Assert.Equal("hello", tokens[3].Value);
        Assert.Equal(MarkdownTokenType.ParagraphBlockEnd, tokens[4].TokenType);
        Assert.Equal(MarkdownTokenType.Text, tokens[5].TokenType);
        Assert.Equal("\n", tokens[5].Value); // the content line's ending
        Assert.Equal(MarkdownTokenType.Text, tokens[6].TokenType);
        Assert.Equal("\n", tokens[6].Value); // the closing fence's ending
        Assert.Equal(MarkdownTokenType.ParagraphBlockStart, tokens[7].TokenType);
        Assert.Equal(MarkdownTokenType.Text, tokens[8].TokenType);
        Assert.Equal("after", tokens[8].Value);
        Assert.Equal(MarkdownTokenType.ParagraphBlockEnd, tokens[9].TokenType);
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestMixedTextAndBold()
    {
        var markdown = "Hello **world**";
        var (tokens, text) = Tokenize(markdown);
        // A plain line is a paragraph: PStart, text, bold, PEnd.
        Assert.Equal(4, tokens.Count);
        Assert.Equal(MarkdownTokenType.ParagraphBlockStart, tokens[0].TokenType);
        Assert.Equal(MarkdownTokenType.Text, tokens[1].TokenType);
        Assert.Equal("Hello ", tokens[1].Value);
        Assert.Equal(MarkdownTokenType.Bold, tokens[2].TokenType);
        Assert.Equal("world", tokens[2].Value);
        Assert.Equal(MarkdownTokenType.ParagraphBlockEnd, tokens[3].TokenType);
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestMixedInlineElements()
    {
        var markdown = "Text with **bold** and *italic* and `code`";
        var (tokens, text) = Tokenize(markdown);
        // A plain line is a paragraph: PStart, inline content, PEnd.
        Assert.Equal(9, tokens.Count);
        Assert.Equal(MarkdownTokenType.ParagraphBlockStart, tokens[0].TokenType);
        Assert.Equal(MarkdownTokenType.Text, tokens[1].TokenType);
        Assert.Equal("Text ", tokens[1].Value);
        Assert.Equal(MarkdownTokenType.Text, tokens[2].TokenType);
        Assert.Equal("with ", tokens[2].Value);
        Assert.Equal(MarkdownTokenType.Bold, tokens[3].TokenType);
        Assert.Equal("bold", tokens[3].Value);
        Assert.Equal(MarkdownTokenType.Text, tokens[4].TokenType);
        Assert.Equal(" and ", tokens[4].Value);
        Assert.Equal(MarkdownTokenType.Italic, tokens[5].TokenType);
        Assert.Equal("italic", tokens[5].Value);
        Assert.Equal(MarkdownTokenType.Text, tokens[6].TokenType);
        Assert.Equal(" and ", tokens[6].Value);
        Assert.Equal(MarkdownTokenType.CodeInline, tokens[7].TokenType);
        Assert.Equal("code", tokens[7].Value);
        Assert.Equal(MarkdownTokenType.ParagraphBlockEnd, tokens[8].TokenType);
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestMultilineDocument()
    {
        var markdown = @"# Title
This is text.
## Subtitle
More text.";

        var (tokens, text) = Tokenize(markdown);

        // Verify we have the key tokens (headings have empty value, content via inline tokens)
        Assert.Contains(tokens, t => t.TokenType == MarkdownTokenType.Heading && ((HeadingMetadata)t.Metadata!).Level == 1);
        Assert.Contains(tokens, t => t.TokenType == MarkdownTokenType.Text && t.Value == "Title"); // Inline token
        Assert.Contains(tokens, t => t.TokenType == MarkdownTokenType.Text && t.Value.Contains("This "));
        Assert.Contains(tokens, t => t.TokenType == MarkdownTokenType.Text && t.Value.Contains("is "));
        Assert.Contains(tokens, t => t.TokenType == MarkdownTokenType.Text && t.Value.Contains("text."));
        Assert.Contains(tokens, t => t.TokenType == MarkdownTokenType.Heading && ((HeadingMetadata)t.Metadata!).Level == 2);
        Assert.Contains(tokens, t => t.TokenType == MarkdownTokenType.Text && t.Value == "Subtitle"); // Inline token
        Assert.Contains(tokens, t => t.TokenType == MarkdownTokenType.Text && t.Value.Contains("More "));
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestListWithMultipleItems()
    {
        var markdown = "- Item 1\n- Item 2\n- Item 3";

        var (tokens, text) = Tokenize(markdown);
        // Each item's closing line break is emitted by the item sub-document: a
        // Text("\n") separator between items. The last item's line has no ending
        // here, so the stream ends at ListEnd.
        // Stream: ListStart, [item, PStart, text, text, PEnd] x3 with separators between,
        // ListEnd = 19 tokens.
        Assert.Equal(19, tokens.Count);
        Assert.Equal(MarkdownTokenType.ListStart, tokens[0].TokenType);
        Assert.Equal(MarkdownTokenType.UnorderedListItem, tokens[1].TokenType);
        Assert.Equal(string.Empty, tokens[1].Value); // List items have empty value
        Assert.Equal(MarkdownTokenType.ParagraphBlockStart, tokens[2].TokenType);
        Assert.Equal(MarkdownTokenType.Text, tokens[3].TokenType);
        Assert.Equal("Item ", tokens[3].Value);
        Assert.Equal(MarkdownTokenType.Text, tokens[4].TokenType);
        Assert.Equal("1", tokens[4].Value);
        Assert.Equal(MarkdownTokenType.ParagraphBlockEnd, tokens[5].TokenType);
        Assert.Equal(MarkdownTokenType.Text, tokens[6].TokenType);
        Assert.Equal("\n", tokens[6].Value); // item 1's closing newline
        Assert.Equal(MarkdownTokenType.UnorderedListItem, tokens[7].TokenType);
        Assert.Equal(string.Empty, tokens[7].Value);
        Assert.Equal(MarkdownTokenType.ParagraphBlockStart, tokens[8].TokenType);
        Assert.Equal(MarkdownTokenType.Text, tokens[9].TokenType);
        Assert.Equal("Item ", tokens[9].Value);
        Assert.Equal(MarkdownTokenType.Text, tokens[10].TokenType);
        Assert.Equal("2", tokens[10].Value);
        Assert.Equal(MarkdownTokenType.ParagraphBlockEnd, tokens[11].TokenType);
        Assert.Equal(MarkdownTokenType.Text, tokens[12].TokenType);
        Assert.Equal("\n", tokens[12].Value); // item 2's closing newline
        Assert.Equal(MarkdownTokenType.UnorderedListItem, tokens[13].TokenType);
        Assert.Equal(MarkdownTokenType.ParagraphBlockStart, tokens[14].TokenType);
        Assert.Equal(MarkdownTokenType.Text, tokens[15].TokenType);
        Assert.Equal("Item ", tokens[15].Value);
        Assert.Equal(MarkdownTokenType.Text, tokens[16].TokenType);
        Assert.Equal("3", tokens[16].Value);
        Assert.Equal(MarkdownTokenType.ParagraphBlockEnd, tokens[17].TokenType);
        Assert.Equal(MarkdownTokenType.ListEnd, tokens[18].TokenType);
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestListWithTrickyCppMultipleItems()
    {
        var markdown = "**supported languages**:\n- c/c++\n- java\n";
        var (tokens, text) = Tokenize(markdown);
        Assert.Equal(2, tokens.Where(t => t.TokenType == MarkdownTokenType.UnorderedListItem).Count());
    }

    [Fact]
    public void TestComplexDocument()
    {
        var markdown = @"# My Document

This is **bold** and *italic*.

## Code Example

```csharp
var x = 1;
```

Visit [Google](https://google.com) for more.";

        var (tokens, text) = Tokenize(markdown);

        // Verify we have expected tokens (headings have empty value, content via inline tokens)
        Assert.Contains(tokens, t => t.TokenType == MarkdownTokenType.Heading && ((HeadingMetadata)t.Metadata!).Level == 1);
        Assert.Contains(tokens, t => t.TokenType == MarkdownTokenType.Text && t.Value == "My Document"); // Inline token
        Assert.Contains(tokens, t => t.TokenType == MarkdownTokenType.Bold && t.Value == "bold");
        Assert.Contains(tokens, t => t.TokenType == MarkdownTokenType.Italic && t.Value == "italic");
        Assert.Contains(tokens, t => t.TokenType == MarkdownTokenType.Heading && ((HeadingMetadata)t.Metadata!).Level == 2);
        Assert.Contains(tokens, t => t.TokenType == MarkdownTokenType.Text && t.Value == "Code Example"); // Inline token
        Assert.Contains(tokens, t => t.TokenType == MarkdownTokenType.CodeBlock && string.IsNullOrEmpty(t.Value)); // Code block has empty value
        Assert.Contains(tokens, t => t.TokenType == MarkdownTokenType.Link && t.Value == "[Google](https://google.com)");
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestEmptyInput()
    {
        var markdown = "";
        var (tokens, text) = Tokenize(markdown);
        Assert.Empty(tokens);
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestNewlineOnly()
    {
        var markdown = "\n";
        var (tokens, text) = Tokenize(markdown);
        Assert.Single(tokens);
        Assert.Equal(MarkdownTokenType.Text, tokens[0].TokenType);
        Assert.Equal("\n", tokens[0].Value);
        Assert.Equal(markdown, text);
    }

    // Whitespace fidelity: the token stream is a faithful representation of the input. A
    // newline at a paragraph boundary is emitted after the PEnd as a plain Text("\n")
    // separator, so no newline of the input is ever dropped and the blank-line count is
    // preserved (no normalization). These tests are the guard that would have caught the
    // "blank line drops newlines" regression.

    [Fact]
    public void TestTrailingNewlineIsPreserved()
    {
        var markdown = "A\n";
        var (tokens, text) = Tokenize(markdown);
        // The document's trailing newline survives as a Text("\n") separator after the PEnd.
        Assert.Equal(4, tokens.Count);
        Assert.Equal(MarkdownTokenType.ParagraphBlockStart, tokens[0].TokenType);
        Assert.Equal(MarkdownTokenType.Text, tokens[1].TokenType);
        Assert.Equal("A", tokens[1].Value);
        Assert.Equal(MarkdownTokenType.ParagraphBlockEnd, tokens[2].TokenType);
        Assert.Equal(MarkdownTokenType.Text, tokens[3].TokenType);
        Assert.Equal("\n", tokens[3].Value);
        Assert.Equal(markdown, text);
        Assert.Equal(markdown, TokenText(tokens));
    }

    [Fact]
    public void TestTripleBlankLinePreservesExactNewlineCount()
    {
        var markdown = "A\n\n\nB";
        var (tokens, text) = Tokenize(markdown);
        // Three newlines total (A's closing newline + two blank lines). The blank-line count
        // is preserved exactly - no normalization - so ascii-art layout survives.
        Assert.Equal(markdown, text);
        Assert.Equal(markdown, TokenText(tokens));
        var newlines = tokens.Where(t => t.TokenType == MarkdownTokenType.Text && t.Value == "\n").ToList();
        Assert.Equal(3, newlines.Count);
        // The three newline separators sit between the two paragraphs, after the first PEnd.
        Assert.Equal(9, tokens.Count);
        Assert.Equal(MarkdownTokenType.ParagraphBlockEnd, tokens[2].TokenType);
        Assert.Equal(MarkdownTokenType.Text, tokens[3].TokenType);
        Assert.Equal(MarkdownTokenType.Text, tokens[4].TokenType);
        Assert.Equal(MarkdownTokenType.Text, tokens[5].TokenType);
        Assert.Equal(MarkdownTokenType.ParagraphBlockStart, tokens[6].TokenType);
    }

    [Fact]
    public void TestBlankLineBeforeHeading()
    {
        var markdown = "A\n\n# H";
        var (tokens, text) = Tokenize(markdown);
        Assert.Equal(7, tokens.Count);
        Assert.Equal(MarkdownTokenType.ParagraphBlockStart, tokens[0].TokenType);
        Assert.Equal(MarkdownTokenType.Text, tokens[1].TokenType);
        Assert.Equal("A", tokens[1].Value);
        Assert.Equal(MarkdownTokenType.ParagraphBlockEnd, tokens[2].TokenType);
        Assert.Equal(MarkdownTokenType.Text, tokens[3].TokenType);
        Assert.Equal("\n", tokens[3].Value); // A's closing newline, after the PEnd
        Assert.Equal(MarkdownTokenType.Text, tokens[4].TokenType);
        Assert.Equal("\n", tokens[4].Value); // the blank line
        Assert.Equal(MarkdownTokenType.Heading, tokens[5].TokenType);
        Assert.Equal(MarkdownTokenType.Text, tokens[6].TokenType);
        Assert.Equal("H", tokens[6].Value);
        // The heading marker and the closing newline are consumed by the heading construct;
        // the body text plus the separators equal the paragraph-and-blank portion.
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestBlankLineBeforeList()
    {
        var markdown = "A\n\n- item";
        var (tokens, text) = Tokenize(markdown);
        Assert.Equal(11, tokens.Count);
        Assert.Equal(MarkdownTokenType.ParagraphBlockStart, tokens[0].TokenType);
        Assert.Equal(MarkdownTokenType.Text, tokens[1].TokenType);
        Assert.Equal("A", tokens[1].Value);
        Assert.Equal(MarkdownTokenType.ParagraphBlockEnd, tokens[2].TokenType);
        Assert.Equal(MarkdownTokenType.Text, tokens[3].TokenType);
        Assert.Equal("\n", tokens[3].Value);
        Assert.Equal(MarkdownTokenType.Text, tokens[4].TokenType);
        Assert.Equal("\n", tokens[4].Value);
        Assert.Equal(MarkdownTokenType.ListStart, tokens[5].TokenType);
        Assert.Equal(MarkdownTokenType.UnorderedListItem, tokens[6].TokenType);
        Assert.Equal(MarkdownTokenType.ParagraphBlockStart, tokens[7].TokenType);
        Assert.Equal(MarkdownTokenType.Text, tokens[8].TokenType);
        Assert.Equal("item", tokens[8].Value);
        Assert.Equal(MarkdownTokenType.ParagraphBlockEnd, tokens[9].TokenType);
        Assert.Equal(MarkdownTokenType.ListEnd, tokens[10].TokenType);
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestBlankLineBeforeCodeFence()
    {
        var markdown = "A\n\n```";
        var (tokens, text) = Tokenize(markdown);
        Assert.Equal(6, tokens.Count);
        Assert.Equal(MarkdownTokenType.ParagraphBlockStart, tokens[0].TokenType);
        Assert.Equal(MarkdownTokenType.Text, tokens[1].TokenType);
        Assert.Equal("A", tokens[1].Value);
        Assert.Equal(MarkdownTokenType.ParagraphBlockEnd, tokens[2].TokenType);
        Assert.Equal(MarkdownTokenType.Text, tokens[3].TokenType);
        Assert.Equal("\n", tokens[3].Value);
        Assert.Equal(MarkdownTokenType.Text, tokens[4].TokenType);
        Assert.Equal("\n", tokens[4].Value);
        Assert.Equal(MarkdownTokenType.CodeBlock, tokens[5].TokenType);
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestCrlfInputIsFaithfulAfterHouseNormalization()
    {
        // CRLF line endings are normalized to LF by the house rule; the newline count and
        // the surrounding text are preserved, so the token text equals the LF-normalized input.
        var markdown = "one\r\n\r\ntwo";
        var (tokens, text) = Tokenize(markdown);
        Assert.Equal(8, tokens.Count);
        Assert.Equal(MarkdownTokenType.ParagraphBlockStart, tokens[0].TokenType);
        Assert.Equal(MarkdownTokenType.Text, tokens[1].TokenType);
        Assert.Equal("one", tokens[1].Value);
        Assert.Equal(MarkdownTokenType.ParagraphBlockEnd, tokens[2].TokenType);
        Assert.Equal(MarkdownTokenType.Text, tokens[3].TokenType);
        Assert.Equal("\n", tokens[3].Value);
        Assert.Equal(MarkdownTokenType.Text, tokens[4].TokenType);
        Assert.Equal("\n", tokens[4].Value);
        Assert.Equal(MarkdownTokenType.ParagraphBlockStart, tokens[5].TokenType);
        Assert.Equal(MarkdownTokenType.Text, tokens[6].TokenType);
        Assert.Equal("two", tokens[6].Value);
        Assert.Equal(MarkdownTokenType.ParagraphBlockEnd, tokens[7].TokenType);
        Assert.Equal(markdown.Replace("\r\n", "\n"), TokenText(tokens));
    }

    [Fact]
    public void TestCrlfTrailingNewlineIsPreserved()
    {
        var markdown = "A\r\n";
        var (tokens, text) = Tokenize(markdown);
        Assert.Equal(4, tokens.Count);
        Assert.Equal(MarkdownTokenType.Text, tokens[3].TokenType);
        Assert.Equal("\n", tokens[3].Value);
        Assert.Equal("A\n", TokenText(tokens));
    }

    // The structural fidelity invariant for prose-only documents (paragraphs + blank lines):
    // the concatenation of every token value equals the (LF-normalized) input. This single
    // invariant is the guard that would have caught the "blank line drops newlines" bug and
    // protects all future tokenizer changes to prose. Marker constructs (lists, quotes,
    // fences) consume their left-side syntax by design, so the strict invariant applies here
    // only to prose; per-construct tests keep subtracting their consumed markers as before.

    [Theory]
    [InlineData("para one\n\npara two\n\npara three\n")]
    [InlineData("para one\r\n\r\npara two\r\n\r\npara three")]
    [InlineData("single line")]
    [InlineData("line one\nline two\n\nline three\nline four")]
    public void TestProseTokenTextEqualsInput(string markdown)
    {
        var (tokens, text) = Tokenize(markdown);
        Assert.Equal(markdown.Replace("\r\n", "\n"), TokenText(tokens));
        // No Text("\n") separator may ever be produced inside an open paragraph: every newline
        // separator sits after a PEnd. Verify the token stream is balanced and well-formed.
        Assert.Equal(
            tokens.Count(t => t.TokenType == MarkdownTokenType.ParagraphBlockStart),
            tokens.Count(t => t.TokenType == MarkdownTokenType.ParagraphBlockEnd));
    }

    [Fact]
    public void TestBoldWithinText()
    {
        var markdown = "Start **bold** end";
        var (tokens, text) = Tokenize(markdown);
        // A plain line is a paragraph: PStart, text, bold, text, PEnd.
        Assert.Equal(5, tokens.Count);
        Assert.Equal(MarkdownTokenType.ParagraphBlockStart, tokens[0].TokenType);
        Assert.Equal(MarkdownTokenType.Text, tokens[1].TokenType);
        Assert.Equal("Start ", tokens[1].Value);
        Assert.Equal(MarkdownTokenType.Bold, tokens[2].TokenType);
        Assert.Equal("bold", tokens[2].Value);
        Assert.Equal(MarkdownTokenType.Text, tokens[3].TokenType);
        Assert.Equal(" end", tokens[3].Value);
        Assert.Equal(MarkdownTokenType.ParagraphBlockEnd, tokens[4].TokenType);
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestLinkFollowedByText()
    {
        var markdown = "[link](url) text";
        var (tokens, text) = Tokenize(markdown);
        // A plain line is a paragraph: PStart, link, text, PEnd.
        Assert.Equal(4, tokens.Count);
        Assert.Equal(MarkdownTokenType.ParagraphBlockStart, tokens[0].TokenType);
        Assert.Equal(MarkdownTokenType.Link, tokens[1].TokenType);
        Assert.Equal("[link](url)", tokens[1].Value);
        Assert.Equal(MarkdownTokenType.Text, tokens[2].TokenType);
        Assert.Equal(" text", tokens[2].Value);
        Assert.Equal(MarkdownTokenType.ParagraphBlockEnd, tokens[3].TokenType);
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestMultipleEmojisSeparated()
    {
        var markdown = ":smile: and :wink:";
        var (tokens, text) = Tokenize(markdown);
        // A plain line is a paragraph: PStart, emoji, text, emoji, PEnd.
        Assert.Equal(5, tokens.Count);
        Assert.Equal(MarkdownTokenType.ParagraphBlockStart, tokens[0].TokenType);
        Assert.Equal(MarkdownTokenType.Emoji, tokens[1].TokenType);
        Assert.Equal("smile", tokens[1].Value);
        Assert.Equal(MarkdownTokenType.Text, tokens[2].TokenType);
        Assert.Equal(" and ", tokens[2].Value);
        Assert.Equal(MarkdownTokenType.Emoji, tokens[3].TokenType);
        Assert.Equal("wink", tokens[3].Value);
        Assert.Equal(MarkdownTokenType.ParagraphBlockEnd, tokens[4].TokenType);
        Assert.Equal(markdown, text);
    }

    [Fact]
    public async Task TestCancellation()
    {
        // Create a large markdown to parse
        var largeMarkdown = string.Join("\n\n", Enumerable.Range(1, 1000).Select(i => $"# Heading {i}\n\nSome text for paragraph {i}."));

        using var cts = new CancellationTokenSource();
        var tokens = new List<MarkdownToken>();
        int tokenCount = 0;

        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(largeMarkdown));

        // Cancel after a few tokens
        var parseTask = Task.Run(async () =>
        {
            await MarkdownTokenizer.Create().ParseAsync(stream, cts.Token, async token => 
            {
                tokens.Add(token);
                tokenCount++;
                if (tokenCount == 20)
                {
                    cts.Cancel();
                }
            });
        }, TestContext.Current.CancellationToken);

        await parseTask;

        // Should have stopped early
        Assert.True(tokenCount < 1000, "Tokenization should have been cancelled");
    }

    [Fact]
    public async Task TestParseInlinesCompletesWhenSectionIsConsumed()
    {
        var parseCompleted = false;
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes("# Heading\n"));

        await MarkdownTokenizer.Create().ParseAsync(stream, async token =>
        {
            if (token.Metadata is HeadingMetadata headingMeta)
            {
                await headingMeta.ParseInlinesAsync(_ => Task.CompletedTask);
                parseCompleted = true;
            }
        });
        Assert.True(parseCompleted, "The inline parse should have completed when the section was consumed");
    }

    [Fact]
    public async Task TestParseInlinesCompletesBeforeSubsequentTokens()
    {
        var tokens = new List<MarkdownToken>();
        var headingInlinesDone = false;

        using var stream = new MemoryStream(Encoding.UTF8.GetBytes("# Heading\nText after"));

        await MarkdownTokenizer.Create().ParseAsync(stream, async token =>
        {
            tokens.Add(token);

            if (token.Metadata is HeadingMetadata headingMeta)
            {
                await headingMeta.ParseInlinesAsync(_ => Task.CompletedTask);
                headingInlinesDone = true;
                // The await completes before the parser has emitted subsequent tokens,
                // so at this point only the heading token and its inline content
                // have been collected.
            }
        });

        Assert.True(headingInlinesDone, "The heading inline parse should have completed");

        // Verify the full token stream was produced after the inline parse
        Assert.Contains(tokens, t => t.TokenType == MarkdownTokenType.Heading);
        Assert.Contains(tokens, t => t.TokenType == MarkdownTokenType.Text && t.Value.StartsWith("Text"));
    }

    [Fact]
    public void TestFootnoteReferenceInline()
    {
        var markdown = "See note[^1].";
        var (tokens, text) = Tokenize(markdown);
        // A paragraph with an inline footnote reference: PStart, text words, reference,
        // text, PEnd (the text before the reference is emitted word by word, like any
        // other paragraph text).
        Assert.Equal(6, tokens.Count);
        Assert.Equal(MarkdownTokenType.ParagraphBlockStart, tokens[0].TokenType);
        Assert.Equal(MarkdownTokenType.Text, tokens[1].TokenType);
        Assert.Equal("See ", tokens[1].Value);
        Assert.Equal(MarkdownTokenType.Text, tokens[2].TokenType);
        Assert.Equal("note", tokens[2].Value);
        Assert.Equal(MarkdownTokenType.FootnoteReference, tokens[3].TokenType);
        Assert.Equal("1", tokens[3].Value);
        Assert.IsType<FootnoteMetadata>(tokens[3].Metadata);
        Assert.Equal("1", ((FootnoteMetadata)tokens[3].Metadata!).Id);
        Assert.Equal(MarkdownTokenType.Text, tokens[4].TokenType);
        Assert.Equal(".", tokens[4].Value);
        Assert.Equal(MarkdownTokenType.ParagraphBlockEnd, tokens[5].TokenType);
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestFootnoteReferenceWordIdentifier()
    {
        var markdown = "See[^note-a_1].";
        var (tokens, text) = Tokenize(markdown);
        var reference = Assert.Single(tokens, t => t.TokenType == MarkdownTokenType.FootnoteReference);
        Assert.Equal("note-a_1", reference.Value);
        Assert.Equal("note-a_1", ((FootnoteMetadata)reference.Metadata!).Id);
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestFootnoteReferenceRequiresNonEmptyId()
    {
        var markdown = "[^] not a reference";
        var (tokens, text) = Tokenize(markdown);
        Assert.DoesNotContain(tokens, t => t.TokenType == MarkdownTokenType.FootnoteReference);
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestFootnoteReferenceWithSpaceIsNotAReference()
    {
        var markdown = "[^a b]";
        var (tokens, text) = Tokenize(markdown);
        Assert.DoesNotContain(tokens, t => t.TokenType == MarkdownTokenType.FootnoteReference);
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestFootnoteReferenceFollowedByParenIsALink()
    {
        var markdown = "[^a](url)";
        var (tokens, text) = Tokenize(markdown);
        // "[^a](url)" is a link attempt (the ']' is followed by '('), not a reference.
        Assert.DoesNotContain(tokens, t => t.TokenType == MarkdownTokenType.FootnoteReference);
        Assert.Contains(tokens, t => t.TokenType == MarkdownTokenType.Link);
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestFootnoteDefinitionSimple()
    {
        var markdown = "[^1]: the note";
        var (tokens, text) = Tokenize(markdown);
        // A definition is a block: the token carries no value, and its content is a full
        // markdown sub-document (here a paragraph, whose text is emitted word by word).
        Assert.Equal(5, tokens.Count);
        Assert.Equal(MarkdownTokenType.FootnoteDefinition, tokens[0].TokenType);
        Assert.Equal(string.Empty, tokens[0].Value);
        Assert.IsType<FootnoteDefinitionMetadata>(tokens[0].Metadata);
        Assert.Equal("1", ((FootnoteDefinitionMetadata)tokens[0].Metadata!).Id);
        Assert.Equal(MarkdownTokenType.ParagraphBlockStart, tokens[1].TokenType);
        Assert.Equal("the ", tokens[2].Value);
        Assert.Equal("note", tokens[3].Value);
        Assert.Equal(MarkdownTokenType.ParagraphBlockEnd, tokens[4].TokenType);
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestFootnoteDefinitionMultiLineContent()
    {
        var markdown = "[^1]: first\nsecond\n\npara";
        var (tokens, text) = Tokenize(markdown);
        // The definition's content spans its continuation lines as one sub-paragraph (the
        // inner soft break stays a soft break) and ends at the blank line; the following
        // paragraph is tokenized as usual.
        Assert.Equal(MarkdownTokenType.FootnoteDefinition, tokens[0].TokenType);
        Assert.Equal("1", ((FootnoteDefinitionMetadata)tokens[0].Metadata!).Id);
        Assert.Equal(MarkdownTokenType.ParagraphBlockStart, tokens[1].TokenType);
        Assert.Equal("first", tokens[2].Value);
        Assert.Equal("\n", tokens[3].Value); // the in-paragraph soft break
        Assert.Equal("second", tokens[4].Value);
        Assert.Equal(MarkdownTokenType.ParagraphBlockEnd, tokens[5].TokenType);
        // The definition ends at the blank line: its sub-document flushes the definition's
        // closing newline, and the blank line's own newline is emitted by the parent - a
        // container boundary never eats a newline.
        Assert.Equal(MarkdownTokenType.Text, tokens[6].TokenType);
        Assert.Equal("\n", tokens[6].Value); // the definition's closing newline
        Assert.Equal(MarkdownTokenType.Text, tokens[7].TokenType);
        Assert.Equal("\n", tokens[7].Value); // the blank line
        Assert.Equal(MarkdownTokenType.ParagraphBlockStart, tokens[8].TokenType);
        Assert.Equal("para", tokens[9].Value);
        Assert.Equal(MarkdownTokenType.ParagraphBlockEnd, tokens[10].TokenType);
        Assert.Equal(11, tokens.Count);
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestFootnoteDefinitionWordIdentifier()
    {
        var markdown = "[^note]: a remark";
        var (tokens, text) = Tokenize(markdown);
        var definition = Assert.Single(tokens, t => t.TokenType == MarkdownTokenType.FootnoteDefinition);
        Assert.Equal(string.Empty, definition.Value);
        Assert.Equal("note", ((FootnoteDefinitionMetadata)definition.Metadata!).Id);
        Assert.Contains(tokens, t => t.TokenType == MarkdownTokenType.Text && t.Value == "a ");
        Assert.Contains(tokens, t => t.TokenType == MarkdownTokenType.Text && t.Value == "remark");
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestFootnoteDefinitionStopsAtNextDefinition()
    {
        var markdown = "[^a]: one\n[^b]: two";
        var (tokens, text) = Tokenize(markdown);
        // A definition line ends the previous definition; both are separate container tokens.
        var definitions = tokens.Where(t => t.TokenType == MarkdownTokenType.FootnoteDefinition).ToList();
        Assert.Equal(2, definitions.Count);
        Assert.Equal("a", ((FootnoteDefinitionMetadata)definitions[0].Metadata!).Id);
        Assert.Equal("b", ((FootnoteDefinitionMetadata)definitions[1].Metadata!).Id);
        // Each definition's content is its own paragraph inside its sub-document.
        Assert.Equal(2, tokens.Count(t => t.TokenType == MarkdownTokenType.ParagraphBlockStart));
        Assert.Contains(tokens, t => t.TokenType == MarkdownTokenType.Text && t.Value == "one");
        Assert.Contains(tokens, t => t.TokenType == MarkdownTokenType.Text && t.Value == "two");
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestFootnoteDefinitionStopsAtBlankLine()
    {
        var markdown = "[^a]: one\n\nb";
        var (tokens, text) = Tokenize(markdown);
        // A blank line ends the definition; the following line is a normal paragraph.
        var definitions = tokens.Where(t => t.TokenType == MarkdownTokenType.FootnoteDefinition).ToList();
        Assert.Single(definitions);
        Assert.Contains(tokens, t => t.TokenType == MarkdownTokenType.Text && t.Value == "b");
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestFootnoteDefinitionAfterParagraphClosesParagraphFirst()
    {
        var markdown = "[^a]: one\n\npara two\n\n[^b]: three";
        var (tokens, text) = Tokenize(markdown);
        // The paragraph replayed after the first definition's handoff must close at its
        // blank line, before the second definition token: the definition never nests
        // inside an open paragraph.
        var definitions = tokens.Where(t => t.TokenType == MarkdownTokenType.FootnoteDefinition).ToList();
        Assert.Equal(2, definitions.Count);
        int paragraphEnd = tokens.FindIndex(t => t.TokenType == MarkdownTokenType.ParagraphBlockEnd);
        int secondDefinition = tokens.FindIndex(t => t.TokenType == MarkdownTokenType.FootnoteDefinition
            && ((FootnoteDefinitionMetadata)t.Metadata!).Id == "b");
        Assert.True(paragraphEnd >= 0, "the paragraph between the definitions must close");
        Assert.True(secondDefinition > paragraphEnd, "the second definition must follow the paragraph end");
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestFootnoteDefinitionInsideBlockquoteStripsMarkers()
    {
        var markdown = "> [^1]: quoted **note**\n> continued";
        var (tokens, text) = Tokenize(markdown);
        // Inside a quote the definition is recognized after the marker strip, and the
        // markers are stripped from the content lines as well: the content parses as
        // inline markup (bold) inside the quote's sub-document.
        var definition = Assert.Single(tokens, t => t.TokenType == MarkdownTokenType.FootnoteDefinition);
        Assert.Equal("1", ((FootnoteDefinitionMetadata)definition.Metadata!).Id);
        Assert.Contains(tokens, t => t.TokenType == MarkdownTokenType.Bold && t.Value == "note");
        Assert.Contains(tokens, t => t.TokenType == MarkdownTokenType.Text && t.Value == "continued");
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestFootnoteDefinitionContentParsesInlineMarkup()
    {
        var markdown = "[^note]: This has **bold** and `code` and a [link](https://x.com).";
        var (tokens, text) = Tokenize(markdown);
        // No literal markup leaks: the definition's content streams as markdown tokens.
        Assert.Contains(tokens, t => t.TokenType == MarkdownTokenType.Bold && t.Value == "bold");
        Assert.Contains(tokens, t => t.TokenType == MarkdownTokenType.CodeInline);
        Assert.Contains(tokens, t => t.TokenType == MarkdownTokenType.Link);
        Assert.DoesNotContain(tokens, t => t.TokenType == MarkdownTokenType.Text && t.Value.Contains("**"));
        Assert.DoesNotContain(tokens, t => t.TokenType == MarkdownTokenType.Text && t.Value.Contains("`"));
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestFootnoteDefinitionWithList()
    {
        var markdown = "[^list]: A definition with a list:\n    - alpha\n    - beta";
        var (tokens, text) = Tokenize(markdown);
        // A list inside the definition streams as real list structure, not literal text.
        Assert.Contains(tokens, t => t.TokenType == MarkdownTokenType.ListStart);
        Assert.Equal(2, tokens.Count(t => t.TokenType == MarkdownTokenType.UnorderedListItem));
        Assert.Contains(tokens, t => t.TokenType == MarkdownTokenType.ListEnd);
        Assert.Contains(tokens, t => t.TokenType == MarkdownTokenType.Text && t.Value == "alpha");
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestFootnoteDefinitionTerminatorOnSameLineIsContent()
    {
        var markdown = "[^1]: first [^2]: x";
        var (tokens, text) = Tokenize(markdown);
        // A definition-shaped marker in the middle of a line is content, not a terminator:
        // the terminator check runs once per line, at the line start. "[^2]" parses as a
        // footnote reference inside the definition's content.
        var definitions = tokens.Where(t => t.TokenType == MarkdownTokenType.FootnoteDefinition).ToList();
        Assert.Single(definitions);
        Assert.Contains(tokens, t => t.TokenType == MarkdownTokenType.FootnoteReference && t.Value == "2");
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestFootnoteDefinitionBlankQuoteLineEndsDefinition()
    {
        var markdown = "> [^1]: quoted note\n>\n> outside";
        var (tokens, text) = Tokenize(markdown);
        // A prefixed blank quote line ends the definition; the following line stays in the
        // quote's sub-document as its own paragraph.
        var definition = Assert.Single(tokens, t => t.TokenType == MarkdownTokenType.FootnoteDefinition);
        Assert.Equal("1", ((FootnoteDefinitionMetadata)definition.Metadata!).Id);
        Assert.Contains(tokens, t => t.TokenType == MarkdownTokenType.Text && t.Value == "outside");
        Assert.Contains(tokens, t => t.TokenType == MarkdownTokenType.Blockquote);
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestFootnoteReferenceAndDefinitionTogether()
    {
        var markdown = "Text[^1]\n\n[^1]: note";
        var (tokens, text) = Tokenize(markdown);
        Assert.Contains(tokens, t => t.TokenType == MarkdownTokenType.FootnoteReference && t.Value == "1");
        var definition = tokens.First(t => t.TokenType == MarkdownTokenType.FootnoteDefinition);
        Assert.Equal("1", ((FootnoteDefinitionMetadata)definition.Metadata!).Id);
        Assert.Contains(tokens, t => t.TokenType == MarkdownTokenType.Text && t.Value == "note");
        Assert.Equal(markdown, text);
    }
}
