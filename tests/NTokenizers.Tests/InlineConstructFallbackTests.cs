using NTokenizers.Markdown;

namespace Markdown;

/// <summary>
/// A failed inline-construct attempt must leave the stream exactly where it found it.
/// </summary>
/// <remarks>
/// Every inline construct (emphasis, code span, subscript, strikethrough, inserted, marked,
/// footnote reference, link) is a paired delimiter run whose closing half may never appear.
/// Scanning for that closing half costs nothing as long as the scan only looks: the moment a
/// failed scan has consumed the characters it walked over, those characters are gone from the
/// stream and whatever structure they carried with them is gone too.
/// <list type="bullet">
/// <item>In a paragraph the consumed run swallows the blank line that ends the block, so two
/// paragraphs merge into one and their separation newlines end up inside a content token.</item>
/// <item>In a table cell the consumed run swallows the <c>|</c> cell delimiters, so the cell
/// text leaks the delimiter and the row grid breaks open.</item>
/// </list>
/// The invariant under test is therefore: <em>a construct that does not match consumes
/// nothing</em>. These tests pin it in every container that holds inline content.
/// </remarks>
public class InlineConstructFallbackTests : MarkdownTokenizerTestBase
{
    private static (List<MarkdownToken> tokens, string text) Tokenize(string markdown)
    {
        var (tokens, text, _) = MarkdownTokenizerTestBase.Tokenize(markdown);
        return (tokens, text);
    }

    /// <summary>
    /// The paired-delimiter runs these tests leave unclosed. Each one is a construct the
    /// tokenizer opens on a single character (or a two-character run) and then scans for its
    /// closing half.
    /// </summary>
    private static readonly string[] UnclosedDelimiters = { "*", "_", "~", "~~", "^", "++", "==", "`" };

    /// <summary>
    /// Asserts the contract for a document that a failed inline scan must not cross: the
    /// delimiter run sits in the first paragraph, a blank line ends it, and a second
    /// paragraph follows. Two paragraphs in, two paragraphs out.
    /// </summary>
    private static void AssertParagraphsStayApart(string markdown)
    {
        var (tokens, text) = Tokenize(markdown);

        Assert.Equal(2, tokens.Count(t => t.TokenType == MarkdownTokenType.ParagraphBlockStart));
        Assert.Equal(2, tokens.Count(t => t.TokenType == MarkdownTokenType.ParagraphBlockEnd));

        // Contract R1: no construct consumes a line ending. A content token therefore never
        // carries a line ending next to text - newlines appear only as whitespace-only
        // separation tokens.
        foreach (var token in tokens.Where(t => t.TokenType == MarkdownTokenType.Text))
        {
            if (token.Value.Any(c => c == '\n' || c == '\r'))
            {
                Assert.True(
                    token.Value.All(char.IsWhiteSpace),
                    $"A content token carries a line ending: [{token.Value.Replace("\n", "\\n")}]. " +
                    "The failed inline scan consumed the block boundary.");
            }
        }

        Assert.Equal(markdown, text);
        Assert.Equal(markdown, TokenText(tokens));
    }

    // ---------------------------------------------------------------- paragraphs

    [Theory]
    [MemberData(nameof(UnclosedDelimiterCases))]
    public void UnclosedDelimiterDoesNotMergeParagraphs(string delimiter)
    {
        AssertParagraphsStayApart("a " + delimiter + "b\n\nnext para\n");
    }

    [Theory]
    [MemberData(nameof(UnclosedDelimiterCases))]
    public void UnclosedDelimiterInBlockquoteDoesNotMergeParagraphs(string delimiter)
    {
        var (tokens, text) = Tokenize("> a " + delimiter + "b\n\nnext para\n");

        Assert.Contains(tokens, t => t.TokenType == MarkdownTokenType.Blockquote);
        Assert.Equal(2, tokens.Count(t => t.TokenType == MarkdownTokenType.ParagraphBlockStart));
        Assert.Equal("> a " + delimiter + "b\n\nnext para\n", text);
    }

    [Theory]
    [MemberData(nameof(UnclosedDelimiterCases))]
    public void UnclosedDelimiterInListItemDoesNotMergeBlocks(string delimiter)
    {
        var (tokens, text) = Tokenize("- a " + delimiter + "b\n\nnext para\n");

        Assert.Contains(tokens, t => t.TokenType == MarkdownTokenType.ListStart);
        Assert.Equal(2, tokens.Count(t => t.TokenType == MarkdownTokenType.ParagraphBlockStart));
        Assert.Equal("- a " + delimiter + "b\n\nnext para\n", text);
    }

    public static IEnumerable<object[]> UnclosedDelimiterCases() =>
        UnclosedDelimiters.Select(d => new object[] { d });

    // --------------------------------------------------------------- table cells

    /// <summary>
    /// Asserts that a cell keeps its structure after an inline construct that did not match:
    /// the cell holds exactly its own text and the trailing delimiter still separates.
    /// </summary>
    [Theory]
    [MemberData(nameof(UnclosedDelimiterCases))]
    public void TableCellKeepsItsDelimiterAfterAFailedInlineAttempt(string delimiter)
    {
        var cell = " a" + delimiter + "b ";
        var (tokens, text) = Tokenize($"|{cell}|\n| - |\n| next |");

        Assert.Contains(tokens, t => t.TokenType == MarkdownTokenType.Text && t.Value == cell);
        Assert.Contains(tokens, t => t.TokenType == MarkdownTokenType.Text && t.Value == " next ");

        // The row grid survived: the header row and the body row (the middle line is the
        // alignment row, which emits TableAlignments) and no delimiter leaked into a cell's text.
        Assert.Equal(2, tokens.Count(t => t.TokenType == MarkdownTokenType.TableRow));
        Assert.DoesNotContain(tokens, t => t.Value.Contains('|'));
        Assert.Equal($"|{cell}|\n| - |\n| next |", text);
    }

    /// <summary>
    /// A cell runs the same inline dispatch as every other container, so a construct that
    /// works in a paragraph works in a cell.
    /// </summary>
    [Fact]
    public void TableCellParsesFootnoteReference()
    {
        var (tokens, text) = Tokenize("| a[^note] |\n| - |\n| next |");

        var reference = Assert.Single(tokens, t => t.TokenType == MarkdownTokenType.FootnoteReference);
        Assert.Equal("note", reference.Value);
        Assert.NotNull(reference.Metadata);
        Assert.Contains(tokens, t => t.TokenType == MarkdownTokenType.Text && t.Value == " a");
        Assert.Contains(tokens, t => t.TokenType == MarkdownTokenType.Text && t.Value == " ");
        Assert.DoesNotContain(tokens, t => t.Value.Contains('|'));
        Assert.Equal("| a[^note] |\n| - |\n| next |", text);
    }

    /// <summary>
    /// <c>~~</c> is a strikethrough, not a subscript: the cell dispatch must test the two-character
    /// run before the single character, the way the shared inline dispatch does.
    /// </summary>
    [Fact]
    public void TableCellParsesStrikethroughNotSubscript()
    {
        var (tokens, _) = Tokenize("| a~~gone~~ |\n| - |\n| next |");

        var strike = Assert.Single(tokens, t => t.TokenType == MarkdownTokenType.Strikethrough);
        Assert.Equal("gone", strike.Value);
        Assert.DoesNotContain(tokens, t => t.TokenType == MarkdownTokenType.Subscript);
    }

    /// <summary>
    /// A backslash escape is resolved inside a cell, and the escaped character does not start
    /// the construct it would otherwise open.
    /// </summary>
    [Fact]
    public void TableCellResolvesBackslashEscape()
    {
        var (tokens, text) = Tokenize(@"| a\*b |" + "\n" + "| - |" + "\n" + "| next |");

        Assert.Contains(tokens, t => t.TokenType == MarkdownTokenType.Text && t.Value == " a*b ");
        Assert.DoesNotContain(tokens, t => t.TokenType == MarkdownTokenType.Italic);
        Assert.Equal(@"| a\*b |" + "\n" + "| - |" + "\n" + "| next |", text);
    }

    /// <summary>
    /// An inline link still parses inside a cell - the fallback work must not regress the
    /// constructs that do match.
    /// </summary>
    [Fact]
    public void TableCellStillParsesLinkAndCode()
    {
        var (tokens, _) = Tokenize("| [a](/u) and `c` |\n| - |\n| next |");

        Assert.Contains(tokens, t => t.TokenType == MarkdownTokenType.Link);
        Assert.Contains(tokens, t => t.TokenType == MarkdownTokenType.CodeInline && t.Value == "c");
    }
}