using NTokenizers.Markdown;
using NTokenizers.Markdown.Metadata;

namespace Markdown;

public class MarkdownTokenizerTableTests : MarkdownTokenizerTestBase
{
    private static (List<MarkdownToken> tokens, string text) Tokenize(string markdown)
    {
        var (tokens, text, _) = MarkdownTokenizerTestBase.Tokenize(markdown);
        return (tokens, text);
    }

    [Fact]
    public void TestTableCell()
    {
        var markdown = "| cell 1 |";
        var (tokens, text) = Tokenize(markdown);
        Assert.Equal(4, tokens.Count);
        Assert.Equal(MarkdownTokenType.Table, tokens[0].TokenType);
        Assert.Equal(string.Empty, tokens[0].Value);
        Assert.Equal(MarkdownTokenType.TableRow, tokens[1].TokenType);
        Assert.Equal(string.Empty, tokens[1].Value);
        Assert.Equal(MarkdownTokenType.TableCell, tokens[2].TokenType);
        Assert.Equal(string.Empty, tokens[2].Value);
        Assert.Equal(MarkdownTokenType.Text, tokens[3].TokenType);
        Assert.Equal(" cell 1 ", tokens[3].Value);
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestTableCellBold()
    {
        var markdown = "|**bold**|";
        var (tokens, text) = Tokenize(markdown);
        Assert.Equal(4, tokens.Count);
        Assert.Equal(MarkdownTokenType.Table, tokens[0].TokenType);
        Assert.Equal(string.Empty, tokens[0].Value);
        Assert.Equal(MarkdownTokenType.TableRow, tokens[1].TokenType);
        Assert.Equal(string.Empty, tokens[1].Value);
        Assert.Equal(MarkdownTokenType.TableCell, tokens[2].TokenType);
        Assert.Equal(string.Empty, tokens[2].Value);
        Assert.Equal(MarkdownTokenType.Bold, tokens[3].TokenType);
        Assert.Equal("bold", tokens[3].Value);
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestTableWithTwoCells()
    {
        var markdown = "| | |";
        var (tokens, text) = Tokenize(markdown);
        Assert.Equal(6, tokens.Count);
        Assert.Equal(MarkdownTokenType.Table, tokens[0].TokenType);
        Assert.Equal(string.Empty, tokens[0].Value);
        Assert.Equal(MarkdownTokenType.TableRow, tokens[1].TokenType);
        Assert.Equal(string.Empty, tokens[1].Value); // Table cells have empty value
        Assert.Equal(MarkdownTokenType.TableCell, tokens[2].TokenType);
        Assert.Equal(string.Empty, tokens[2].Value); // Table cells have empty value
        Assert.Equal(MarkdownTokenType.Text, tokens[3].TokenType);
        Assert.Equal(" ", tokens[3].Value);
        Assert.Equal(MarkdownTokenType.TableCell, tokens[4].TokenType);
        Assert.Equal(string.Empty, tokens[4].Value); // Table cells have empty value
        Assert.Equal(MarkdownTokenType.Text, tokens[5].TokenType);
        Assert.Equal(" ", tokens[5].Value);
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestTableWithTwoRows()
    {
        var markdown = "| |\r\n| |";
        var (tokens, text) = Tokenize(markdown);
        Assert.Equal(7, tokens.Count);
        Assert.Equal(MarkdownTokenType.Table, tokens[0].TokenType);
        Assert.Equal(string.Empty, tokens[0].Value);
        Assert.Equal(MarkdownTokenType.TableRow, tokens[1].TokenType);
        Assert.Equal(string.Empty, tokens[1].Value);
        Assert.Equal(MarkdownTokenType.TableCell, tokens[2].TokenType);
        Assert.Equal(string.Empty, tokens[2].Value);
        Assert.Equal(MarkdownTokenType.Text, tokens[3].TokenType);
        Assert.Equal(" ", tokens[3].Value);
        Assert.Equal(MarkdownTokenType.TableRow, tokens[4].TokenType);
        Assert.Equal(string.Empty, tokens[4].Value);
        Assert.Equal(MarkdownTokenType.TableCell, tokens[5].TokenType);
        Assert.Equal(string.Empty, tokens[5].Value);
        Assert.Equal(MarkdownTokenType.Text, tokens[6].TokenType);
        Assert.Equal(" ", tokens[6].Value);
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestTableAlignments()
    {
        var markdown = "|----|----|---|";
        var (tokens, text) = Tokenize(markdown);
        var tableMetadata = tokens[0].Metadata as TableMetadata;
        Assert.Equal(2, tokens.Count);
        Assert.Equal(MarkdownTokenType.Table, tokens[0].TokenType);
        Assert.Equal(string.Empty, tokens[0].Value);
        Assert.Equal(MarkdownTokenType.TableAlignments, tokens[1].TokenType);
        Assert.Equal(string.Empty, tokens[1].Value);
        Assert.Equal(3, tableMetadata!.Alignments!.Count);
        Assert.Equal(Justify.Left, tableMetadata!.Alignments![0]);
        Assert.Equal(Justify.Left, tableMetadata!.Alignments![1]);
        Assert.Equal(Justify.Left, tableMetadata!.Alignments![2]);
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestTableWithTwoCellsAndAlignment()
    {
        var markdown = "| | | |\r\n|:---|:---:|---:|\r\n";
        var (tokens, text) = Tokenize(markdown);
        var tableMetadata = tokens[0].Metadata as TableMetadata;
        // 9 table tokens plus the table's last line ending: the row grid keeps the endings
        // between rows as structure, but the table's own last ending is block separation
        // (contract R5/D2b), emitted by the tokenizer that owns the line.
        Assert.Equal(10, tokens.Count);
        Assert.Equal(MarkdownTokenType.Table, tokens[0].TokenType);
        Assert.Equal(string.Empty, tokens[0].Value);
        Assert.Equal(MarkdownTokenType.TableRow, tokens[1].TokenType);
        Assert.Equal(string.Empty, tokens[1].Value);
        Assert.Equal(MarkdownTokenType.TableCell, tokens[2].TokenType);
        Assert.Equal(string.Empty, tokens[2].Value);
        Assert.Equal(MarkdownTokenType.Text, tokens[3].TokenType);
        Assert.Equal(" ", tokens[3].Value);
        Assert.Equal(MarkdownTokenType.TableCell, tokens[4].TokenType);
        Assert.Equal(string.Empty, tokens[4].Value);
        Assert.Equal(MarkdownTokenType.Text, tokens[5].TokenType);
        Assert.Equal(" ", tokens[5].Value);
        Assert.Equal(MarkdownTokenType.TableCell, tokens[6].TokenType);
        Assert.Equal(string.Empty, tokens[6].Value);
        Assert.Equal(MarkdownTokenType.Text, tokens[7].TokenType);
        Assert.Equal(" ", tokens[7].Value);
        Assert.Equal(MarkdownTokenType.TableAlignments, tokens[8].TokenType);
        Assert.Equal(string.Empty, tokens[8].Value);
        Assert.Equal(MarkdownTokenType.Text, tokens[9].TokenType);
        Assert.Equal("\n", tokens[9].Value);
        Assert.Equal(Justify.Left, tableMetadata!.Alignments![0]);
        Assert.Equal(Justify.Center, tableMetadata!.Alignments![1]);
        Assert.Equal(Justify.Right, tableMetadata!.Alignments![2]);
        Assert.Equal(markdown, text);
    }

    [Theory]
    [InlineData("| - foo |")]
    [InlineData("| :em: |")]
    [InlineData("| : x |")]
    [InlineData("| a |")]
    public void TestDataRowWhoseFirstCellStartsWithDashOrColonStaysADataRow(string row)
    {
        // The alignment row is decided on the line's whole content. Deciding on its first two
        // characters read a data row whose first cell starts with a space plus '-' or ':' as a
        // second alignment row: the row vanished, with no TableRow, no cells and no content in
        // the stream. Each of these must stay a data row of the table above it.
        var markdown = $"| H |\n| - |\n{row}\n";
        var (tokens, text) = Tokenize(markdown);

        // The header row and this row are rows; the middle line is the table's one alignment row.
        Assert.Equal(1, tokens.Count(t => t.TokenType == MarkdownTokenType.TableAlignments));
        Assert.Equal(2, tokens.Count(t => t.TokenType == MarkdownTokenType.TableRow));

        // Both data rows keep their cell. The cell's content is asserted structurally, because
        // inline parsing rewrites it: "| :em: |" holds an emoji shortcode, which the cell's
        // inline dispatch turns into an Emoji token rather than text.
        Assert.Equal(2, tokens.Count(t => t.TokenType == MarkdownTokenType.TableCell));

        // Nothing was dropped: the faithful text is the input.
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestDelimiterRowOfColonsAloneIsDataNotAlignments()
    {
        // An alignment cell holds at least one '-'; a cell of colons alone is not one. The
        // whole-content check rejects it, where the first-two-characters check read it as an
        // alignment row.
        var markdown = "| H |\n| : | : |\n";
        var (tokens, text) = Tokenize(markdown);

        Assert.Equal(0, tokens.Count(t => t.TokenType == MarkdownTokenType.TableAlignments));
        Assert.Equal(2, tokens.Count(t => t.TokenType == MarkdownTokenType.TableRow));
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestTableInvalidCells()
    {
        var markdown = "|||";
        var (tokens, text) = Tokenize(markdown);
        // A plain line is a paragraph: PStart, text, PEnd.
        Assert.Equal(3, tokens.Count);
        Assert.Equal(MarkdownTokenType.ParagraphBlockStart, tokens[0].TokenType);
        Assert.Equal(MarkdownTokenType.Text, tokens[1].TokenType);
        Assert.Equal("|||", tokens[1].Value);
        Assert.Equal(MarkdownTokenType.ParagraphBlockEnd, tokens[2].TokenType);
        Assert.Equal(markdown, text);
    }

    // Issue #83: a table inside a blockquote is ONE table. Every quoted row and the
    // alignments land inside the single Table token, in the same shape the top-level
    // parse produces; the delimiter row does not split off a degenerate row-less table.

    [Fact]
    public void TestTableInsideBlockquoteIsSingleTable()
    {
        var markdown = "> | A | B |\n> |---|---|\n> | 1 | 2 |\n> | 3 | 4 |";
        var (tokens, text) = Tokenize(markdown);
        var tableMetadata = tokens[1].Metadata as TableMetadata;

        Assert.Equal(MarkdownTokenType.Blockquote, tokens[0].TokenType);
        Assert.Equal(MarkdownTokenType.Table, tokens[1].TokenType);
        Assert.Equal(string.Empty, tokens[1].Value);

        // Header row.
        Assert.Equal(MarkdownTokenType.TableRow, tokens[2].TokenType);
        Assert.Equal(MarkdownTokenType.TableCell, tokens[3].TokenType);
        Assert.Equal(MarkdownTokenType.Text, tokens[4].TokenType);
        Assert.Equal(" A ", tokens[4].Value);
        Assert.Equal(MarkdownTokenType.TableCell, tokens[5].TokenType);
        Assert.Equal(MarkdownTokenType.Text, tokens[6].TokenType);
        Assert.Equal(" B ", tokens[6].Value);

        // Alignments arrive in the SAME Table token, right after the header row.
        Assert.Equal(MarkdownTokenType.TableAlignments, tokens[7].TokenType);
        Assert.Equal(2, tableMetadata!.Alignments!.Count);

        // Body rows follow in the same table.
        Assert.Equal(MarkdownTokenType.TableRow, tokens[8].TokenType);
        Assert.Equal(MarkdownTokenType.TableCell, tokens[9].TokenType);
        Assert.Equal(MarkdownTokenType.Text, tokens[10].TokenType);
        Assert.Equal(" 1 ", tokens[10].Value);
        Assert.Equal(MarkdownTokenType.TableCell, tokens[11].TokenType);
        Assert.Equal(MarkdownTokenType.Text, tokens[12].TokenType);
        Assert.Equal(" 2 ", tokens[12].Value);
        Assert.Equal(MarkdownTokenType.TableRow, tokens[13].TokenType);
        Assert.Equal(MarkdownTokenType.TableCell, tokens[14].TokenType);
        Assert.Equal(MarkdownTokenType.Text, tokens[15].TokenType);
        Assert.Equal(" 3 ", tokens[15].Value);
        Assert.Equal(MarkdownTokenType.TableCell, tokens[16].TokenType);
        Assert.Equal(MarkdownTokenType.Text, tokens[17].TokenType);
        Assert.Equal(" 4 ", tokens[17].Value);

        Assert.Equal(18, tokens.Count); // no extra table, no stray tokens
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestTableInsideBlockquoteCrlf()
    {
        var markdown = "> | a | b |\r\n> |---|---|\r\n> | 1 | 2 |";
        var (tokens, text) = Tokenize(markdown);
        var tableMetadata = tokens[1].Metadata as TableMetadata;

        Assert.Equal(MarkdownTokenType.Blockquote, tokens[0].TokenType);
        Assert.Equal(MarkdownTokenType.Table, tokens[1].TokenType);
        Assert.Equal(2, tableMetadata!.Alignments!.Count);
        Assert.Equal(1, tokens.Count(t => t.TokenType == MarkdownTokenType.Table));
        Assert.Equal(markdown, text);
    }

    // Issue #83: the same single-table rule applies inside nested blockquotes; each level
    // strips its own marker chain, so the table still arrives as one token.

    [Fact]
    public void TestTableInsideNestedBlockquoteIsSingleTable()
    {
        var markdown = "> > | A | B |\n> > |---|---|\n> > | 1 | 2 |";
        var (tokens, text) = Tokenize(markdown);
        var tableMetadata = tokens[2].Metadata as TableMetadata;

        Assert.Equal(MarkdownTokenType.Blockquote, tokens[0].TokenType);
        Assert.Equal(MarkdownTokenType.Blockquote, tokens[1].TokenType);
        Assert.Equal(MarkdownTokenType.Table, tokens[2].TokenType);
        Assert.Equal(MarkdownTokenType.TableRow, tokens[3].TokenType);
        Assert.Equal(MarkdownTokenType.TableCell, tokens[4].TokenType);
        Assert.Equal(MarkdownTokenType.Text, tokens[5].TokenType);
        Assert.Equal(" A ", tokens[5].Value);
        Assert.Equal(MarkdownTokenType.TableCell, tokens[6].TokenType);
        Assert.Equal(MarkdownTokenType.Text, tokens[7].TokenType);
        Assert.Equal(" B ", tokens[7].Value);
        Assert.Equal(MarkdownTokenType.TableAlignments, tokens[8].TokenType);
        Assert.Equal(2, tableMetadata!.Alignments!.Count);
        Assert.Equal(MarkdownTokenType.TableRow, tokens[9].TokenType);
        Assert.Equal(14, tokens.Count);
        Assert.Equal(markdown, text);
    }

    // A quoted line that is not a table row ends the quoted table; the quote itself
    // continues (the quoted paragraph after the table stays inside the same blockquote).

    [Fact]
    public void TestQuotedTableEndsAtNonTableQuotedLine()
    {
        var markdown = "> | a | b |\n> |---|---|\n> after";
        var (tokens, text) = Tokenize(markdown);

        Assert.Equal(1, tokens.Count(t => t.TokenType == MarkdownTokenType.Table));
        Assert.Equal(1, tokens.Count(t => t.TokenType == MarkdownTokenType.Blockquote));
        Assert.Contains(tokens, t => t.TokenType == MarkdownTokenType.TableAlignments);
        // The paragraph after the table is inside the same quote.
        var paragraphIndex = tokens.FindIndex(t => t.TokenType == MarkdownTokenType.ParagraphBlockStart);
        var lastTableIndex = tokens.FindLastIndex(t => t.TokenType == MarkdownTokenType.TableAlignments);
        Assert.True(paragraphIndex > lastTableIndex);
        Assert.Equal(markdown, text);
    }

    // An unquoted '|' line does not continue the quoted table: the quote ends there and
    // the line is parsed in the outer scope (no cross-marker chaining, streaming intact).

    [Fact]
    public void TestQuotedTableEndsAtUnquotedPipeLine()
    {
        var markdown = "> | a | b |\n> |---|---|\n| c | d |";
        var (tokens, text) = Tokenize(markdown);

        // The quoted table (header + alignments) and the outer table are separate.
        Assert.Equal(2, tokens.Count(t => t.TokenType == MarkdownTokenType.Table));
        Assert.Equal(markdown, text);
    }

    // Regression: the contexts that already produced a single table keep doing so.

    [Fact]
    public void TestTableInsideListItemIsSingleTable()
    {
        var markdown = "- | a | b |\n  |---|---|\n  | 1 | 2 |";
        var (tokens, text) = Tokenize(markdown);

        Assert.Equal(1, tokens.Count(t => t.TokenType == MarkdownTokenType.Table));
        Assert.Equal(2, tokens.Count(t => t.TokenType == MarkdownTokenType.TableRow));
        Assert.Contains(tokens, t => t.TokenType == MarkdownTokenType.TableAlignments);
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestTableInsideBlockquotedListItemIsSingleTable()
    {
        var markdown = "> - | a | b |\n>   |---|---|\n>   | 1 | 2 |";
        var (tokens, text) = Tokenize(markdown);

        Assert.Equal(1, tokens.Count(t => t.TokenType == MarkdownTokenType.Table));
        Assert.Equal(2, tokens.Count(t => t.TokenType == MarkdownTokenType.TableRow));
        Assert.Contains(tokens, t => t.TokenType == MarkdownTokenType.TableAlignments);
        Assert.Equal(markdown, text);
    }

    [Fact]
    public void TestTableInsideCustomContainerIsSingleTable()
    {
        var markdown = "::: note\n| a | b |\n|---|---|\n| 1 | 2 |\n:::";
        var (tokens, text) = Tokenize(markdown);

        Assert.Equal(1, tokens.Count(t => t.TokenType == MarkdownTokenType.Table));
        Assert.Equal(2, tokens.Count(t => t.TokenType == MarkdownTokenType.TableRow));
        Assert.Contains(tokens, t => t.TokenType == MarkdownTokenType.TableAlignments);
        Assert.Equal(markdown, text);
    }
}
