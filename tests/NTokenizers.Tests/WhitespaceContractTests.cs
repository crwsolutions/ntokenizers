using NTokenizers.Markdown;

namespace Markdown;

/// <summary>
/// Block-separator whitespace contract tests (issue #84). The contract (spec:
/// <c>Workspace/issue-84-block-separator-whitespace-contract.md</c>, rules R1-R7):
/// <list type="number">
/// <item>R1 - no parser consumes a line ending; only the main loop of the owning tokenizer instance does
/// (carve-out: table row-structure newlines, decision D2b).</item>
/// <item>R2 - every line ending appears in the stream exactly once, as a whitespace-only
/// <see cref="MarkdownTokenType.Text"/> token immediately after the tokens of the line it ends;
/// blank lines emit one token per line ending; CRLF normalizes to <c>\n</c>.</item>
/// <item>R5 - section-internal line endings stay inside their section (paragraph soft breaks,
/// code content lines); the table row grid is structure and never emits whitespace-only text.</item>
/// <item>R7 - end of stream is not special; trailing newlines are emitted like any others.</item>
/// </list>
/// The matrix asserts the exact separator sequence (whitespace-only <see cref="MarkdownTokenType.Text"/>
/// values, in document order) for every block type x {no blank, one blank, two blanks after} x
/// {top level, inside quote, inside list item, inside container, inside footnote definition}.
/// Nesting wrappers follow the ownership rule: a line the innermost container's marker chain carries
/// belongs to the inner sub-document, which emits its line ending; blank lines in these inputs are
/// unmarked and belong to the outermost level.
/// </summary>
public class WhitespaceContractTests : MarkdownTokenizerTestBase
{
    private const string Nl = "\n";

    /// <summary>
    /// The separator tokens of <paramref name="markdown"/>: the values of every whitespace-only
    /// <see cref="MarkdownTokenType.Text"/> token in the flattened stream, in document order.
    /// Structural tokens (list markers, paragraph boundaries, containers) carry empty values and
    /// never match; code sub-tokens are discarded by the base's no-op handlers.
    /// </summary>
    private static string[] SeparatorValues(string markdown)
    {
        var (tokens, _, _) = MarkdownTokenizerTestBase.Tokenize(markdown);
        return tokens
            .Where(t => t.TokenType == MarkdownTokenType.Text
                        && t.Value.Length > 0
                        && t.Value.All(char.IsWhiteSpace))
            .Select(t => t.Value)
            .ToArray();
    }

    // ---------------------------------------------------------------------
    // The matrix: block x blank count x nesting context.
    //
    // Expected pattern: every line ending of the input is one separator, except the documented
    // section-internal classes (R5/D2b/D3a): table row-structure newlines are dropped, and a
    // fenced code block's opening-fence ending and last-content-line ending are consumed by the
    // fence machinery. The indented-code matrix rows already count the last content line's
    // ending as separation (D3a). A container context adds the opening fence's ending
    // (separation before the content starts) and the closing-fence line's ending (its
    // characters are decoration).
    //
    // Deliberate omissions (documented, not gaps):
    // - paragraph x no blank line: an unmarked line continues the paragraph (soft break), so
    //   there is no block boundary to separate. Same for quote/list/footnote-definition blocks
    //   with no blank line at any depth: the following unmarked line lazy-continues the open
    //   paragraph. Those boundaries are covered by the dedicated construct-line tests below.
    // - thematic break inside a list item: "- ---" is ambiguous between a list item and a
    //   thematic break; the tokenizer resolves it as a thematic break, so the item wrapper does
    //   not exist to wrap. (Parse quirk, unrelated to the whitespace contract.)
    // - list inside a container, footnote definition inside a container, with no blank line:
    //   the unindented closing ":::" line lazy-continues the open paragraph (CommonMark lazy
    //   continuation), so there is no container-close boundary.
    // ---------------------------------------------------------------------
    public static TheoryData<string, string, string[]> SeparatorMatrixData { get; } = new()
    {
        // ---------- Top level ----------
        // Paragraph: reference behavior (already lossless today).
        { "top/para/1blank", "para one\n\ntext after", ["\n", "\n"] },
        { "top/para/2blanks", "para one\n\n\ntext after", ["\n", "\n", "\n"] },

        // Heading: today emits nothing after itself (the construct post-step eats its line ending).
        { "top/heading/0blank", "# H\ntext after", ["\n"] },
        { "top/heading/1blank", "# H\n\ntext after", ["\n", "\n"] },
        { "top/heading/2blanks", "# H\n\n\ntext after", ["\n", "\n", "\n"] },

        // Thematic break: same as heading.
        { "top/hr/0blank", "---\ntext after", ["\n"] },
        { "top/hr/1blank", "---\n\ntext after", ["\n", "\n"] },
        { "top/hr/2blanks", "---\n\n\ntext after", ["\n", "\n", "\n"] },

        // Custom container: the opening fence's ending (separation before content), the
        // content line's own ending, and the closing fence's ending are all separation.
        { "top/container/0blank", "::: note\ninside\n:::\ntext after", ["\n", "\n", "\n"] },
        { "top/container/1blank", "::: note\ninside\n:::\n\ntext after", ["\n", "\n", "\n", "\n"] },
        { "top/container/2blanks", "::: note\ninside\n:::\n\n\ntext after", ["\n", "\n", "\n", "\n", "\n"] },

        // Fenced code: the content ends without its final newline and the opening fence's
        // ending is consumed by the fence machinery (section-internal, R5); the closing
        // fence's line ending and any blank lines are separation.
        { "top/fence/0blank", "```\ncode\n```\ntext after", ["\n"] },
        { "top/fence/1blank", "```\ncode\n```\n\ntext after", ["\n", "\n"] },
        { "top/fence/2blanks", "```\ncode\n```\n\n\ntext after", ["\n", "\n", "\n"] },

        // Indented code (D3a): the last content line's ending leaves the content token and
        // becomes separation; trailing blank lines are emitted, not dropped.
        { "top/indent/0blank", "    code\ntext after", ["\n"] },
        { "top/indent/1blank", "    code\n\ntext after", ["\n", "\n"] },
        { "top/indent/2blanks", "    code\n\n\ntext after", ["\n", "\n", "\n"] },

        // Table (D2b): row-structure newlines stay dropped; the last row's line ending is
        // separation. Today the blank line after a table is eaten (the off-by-one).
        { "top/table/0blank", "| a |\n| - |\n| 1 |\ntext after", ["\n"] },
        { "top/table/1blank", "| a |\n| - |\n| 1 |\n\ntext after", ["\n", "\n"] },
        { "top/table/2blanks", "| a |\n| - |\n| 1 |\n\n\ntext after", ["\n", "\n", "\n"] },

        // Blockquote (0 blanks: n/a - lazy continuation; see the construct-line test below).
        { "top/quote/1blank", "> q\n\ntext after", ["\n", "\n"] },
        { "top/quote/2blanks", "> q\n\n\ntext after", ["\n", "\n", "\n"] },

        // List (0 blanks: n/a - lazy continuation; see the two-items test below).
        { "top/list/1blank", "- a\n\ntext after", ["\n", "\n"] },
        { "top/list/2blanks", "- a\n\n\ntext after", ["\n", "\n", "\n"] },

        // Footnote definition (0 blanks: n/a - lazy continuation; see the two-definitions test).
        { "top/footnote/1blank", "[^a]: def\n\ntext after", ["\n", "\n"] },
        { "top/footnote/2blanks", "[^a]: def\n\n\ntext after", ["\n", "\n", "\n"] },

        // ---------- Inside a blockquote ----------
        // Every quoted line (marker chain carried) belongs to the quote sub-document, which
        // emits its line ending; the unmarked blank line and "text after" belong to the outer level.
        { "quote/para/1blank", "> para one\n\ntext after", ["\n", "\n"] },
        { "quote/heading/0blank", "> # H\ntext after", ["\n"] },
        { "quote/heading/1blank", "> # H\n\ntext after", ["\n", "\n"] },
        { "quote/heading/2blanks", "> # H\n\n\ntext after", ["\n", "\n", "\n"] },
        { "quote/hr/0blank", "> ---\ntext after", ["\n"] },
        { "quote/hr/1blank", "> ---\n\ntext after", ["\n", "\n"] },
        { "quote/hr/2blanks", "> ---\n\n\ntext after", ["\n", "\n", "\n"] },
        { "quote/container/0blank", "> ::: note\n> inside\n> :::\ntext after", ["\n", "\n", "\n"] },
        { "quote/container/1blank", "> ::: note\n> inside\n> :::\n\ntext after", ["\n", "\n", "\n", "\n"] },
        { "quote/container/2blanks", "> ::: note\n> inside\n> :::\n\n\ntext after", ["\n", "\n", "\n", "\n", "\n"] },
        { "quote/fence/0blank", "> ```\n> code\n> ```\ntext after", ["\n"] },
        { "quote/fence/1blank", "> ```\n> code\n> ```\n\ntext after", ["\n", "\n"] },
        { "quote/fence/2blanks", "> ```\n> code\n> ```\n\n\ntext after", ["\n", "\n", "\n"] },
        { "quote/indent/0blank", ">     code\ntext after", ["\n"] },
        { "quote/indent/1blank", ">     code\n\ntext after", ["\n", "\n"] },
        { "quote/indent/2blanks", ">     code\n\n\ntext after", ["\n", "\n", "\n"] },
        { "quote/table/0blank", "> | a |\n> | - |\n> | 1 |\ntext after", ["\n"] },
        { "quote/table/1blank", "> | a |\n> | - |\n> | 1 |\n\ntext after", ["\n", "\n"] },
        { "quote/table/2blanks", "> | a |\n> | - |\n> | 1 |\n\n\ntext after", ["\n", "\n", "\n"] },
        { "quote/list/1blank", "> - a\n\ntext after", ["\n", "\n"] },
        { "quote/list/2blanks", "> - a\n\n\ntext after", ["\n", "\n", "\n"] },
        { "quote/quote/1blank", "> > q\n\ntext after", ["\n", "\n"] },
        { "quote/quote/2blanks", "> > q\n\n\ntext after", ["\n", "\n", "\n"] },
        { "quote/footnote/1blank", "> [^a]: def\n\ntext after", ["\n", "\n"] },
        { "quote/footnote/2blanks", "> [^a]: def\n\n\ntext after", ["\n", "\n", "\n"] },

        // ---------- Inside a list item ----------
        // Block lines carry the item's content offset; the unmarked blank line and the
        // unindented "text after" end the item and the list at the outer level.
        { "item/para/1blank", "- para one\n\ntext after", ["\n", "\n"] },
        { "item/heading/0blank", "- # H\ntext after", ["\n"] },
        { "item/heading/1blank", "- # H\n\ntext after", ["\n", "\n"] },
        { "item/heading/2blanks", "- # H\n\n\ntext after", ["\n", "\n", "\n"] },
        { "item/container/0blank", "- ::: note\n  inside\n  :::\ntext after", ["\n", "\n", "\n"] },
        { "item/container/1blank", "- ::: note\n  inside\n  :::\n\ntext after", ["\n", "\n", "\n", "\n"] },
        { "item/container/2blanks", "- ::: note\n  inside\n  :::\n\n\ntext after", ["\n", "\n", "\n", "\n", "\n"] },
        { "item/fence/0blank", "- ```\n  code\n  ```\ntext after", ["\n"] },
        { "item/fence/1blank", "- ```\n  code\n  ```\n\ntext after", ["\n", "\n"] },
        { "item/fence/2blanks", "- ```\n  code\n  ```\n\n\ntext after", ["\n", "\n", "\n"] },
        { "item/indent/0blank", "-     code\ntext after", ["\n"] },
        { "item/indent/1blank", "-     code\n\ntext after", ["\n", "\n"] },
        { "item/indent/2blanks", "-     code\n\n\ntext after", ["\n", "\n", "\n"] },
        { "item/table/0blank", "- | a |\n  | - |\n  | 1 |\ntext after", ["\n"] },
        { "item/table/1blank", "- | a |\n  | - |\n  | 1 |\n\ntext after", ["\n", "\n"] },
        { "item/table/2blanks", "- | a |\n  | - |\n  | 1 |\n\n\ntext after", ["\n", "\n", "\n"] },
        { "item/list/1blank", "- - a\n\ntext after", ["\n", "\n"] },
        { "item/list/2blanks", "- - a\n\n\ntext after", ["\n", "\n", "\n"] },
        { "item/quote/1blank", "- > q\n\ntext after", ["\n", "\n"] },
        { "item/quote/2blanks", "- > q\n\n\ntext after", ["\n", "\n", "\n"] },
        { "item/footnote/1blank", "- [^a]: def\n\ntext after", ["\n", "\n"] },
        { "item/footnote/2blanks", "- [^a]: def\n\n\ntext after", ["\n", "\n", "\n"] },

        // ---------- Inside a custom container ----------
        // The closing ":::" line belongs to the level that opened the container: its characters
        // are decoration, its line ending is separation emitted by the opening level's main loop.
        // Blank lines sit inside the container content (before the closing fence).
        { "cont/para/0blank", "::: note\npara one\n:::\ntext after", ["\n", "\n", "\n"] },
        { "cont/para/1blank", "::: note\npara one\n\n:::\ntext after", ["\n", "\n", "\n", "\n"] },
        { "cont/para/2blanks", "::: note\npara one\n\n\n:::\ntext after", ["\n", "\n", "\n", "\n", "\n"] },
        { "cont/heading/0blank", "::: note\n# H\n:::\ntext after", ["\n", "\n", "\n"] },
        { "cont/heading/1blank", "::: note\n# H\n\n:::\ntext after", ["\n", "\n", "\n", "\n"] },
        { "cont/heading/2blanks", "::: note\n# H\n\n\n:::\ntext after", ["\n", "\n", "\n", "\n", "\n"] },
        { "cont/hr/0blank", "::: note\n---\n:::\ntext after", ["\n", "\n", "\n"] },
        { "cont/hr/1blank", "::: note\n---\n\n:::\ntext after", ["\n", "\n", "\n", "\n"] },
        { "cont/hr/2blanks", "::: note\n---\n\n\n:::\ntext after", ["\n", "\n", "\n", "\n", "\n"] },
        // Nested container: every line ending is separation - both opening fences', the
        // content paragraph's, the inner closing fence's (owned by the outer sub-document)
        // and the outer closing fence's (owned by the top level).
        { "cont/container/0blank", "::: outer\n::: note\ninside\n:::\n:::\ntext after", ["\n", "\n", "\n", "\n", "\n"] },
        { "cont/container/1blank", "::: outer\n::: note\ninside\n:::\n\n:::\ntext after", ["\n", "\n", "\n", "\n", "\n", "\n"] },
        { "cont/container/2blanks", "::: outer\n::: note\ninside\n:::\n\n\n:::\ntext after", ["\n", "\n", "\n", "\n", "\n", "\n", "\n"] },
        // The fence's own opening-fence and last-content-line endings are section-internal
        // (R5): only the closing fence's ending and the blank lines separate here.
        { "cont/fence/0blank", "::: note\n```\ncode\n```\n:::\ntext after", ["\n", "\n", "\n"] },
        { "cont/fence/1blank", "::: note\n```\ncode\n```\n\n:::\ntext after", ["\n", "\n", "\n", "\n"] },
        { "cont/fence/2blanks", "::: note\n```\ncode\n```\n\n\n:::\ntext after", ["\n", "\n", "\n", "\n", "\n"] },
        // Indented code inside a container: the opening fence's ending, the block's last
        // content line ending (D3a), any blank line and the closing fence's ending all
        // separate - the same count as a paragraph in the same position.
        { "cont/indent/0blank", "::: note\n    code\n:::\ntext after", ["\n", "\n", "\n"] },
        { "cont/indent/1blank", "::: note\n    code\n\n:::\ntext after", ["\n", "\n", "\n", "\n"] },
        { "cont/indent/2blanks", "::: note\n    code\n\n\n:::\ntext after", ["\n", "\n", "\n", "\n", "\n"] },
        // Table in a container: the same count as indented code in the same position. Only
        // the endings *between* rows are row structure (R5/D2b); the table's last row ending
        // separates like any other block's last line.
        { "cont/table/0blank", "::: note\n| a |\n| - |\n| 1 |\n:::\ntext after", ["\n", "\n", "\n"] },
        { "cont/table/1blank", "::: note\n| a |\n| - |\n| 1 |\n\n:::\ntext after", ["\n", "\n", "\n", "\n"] },
        { "cont/table/2blanks", "::: note\n| a |\n| - |\n| 1 |\n\n\n:::\ntext after", ["\n", "\n", "\n", "\n", "\n"] },
        { "cont/quote/0blank", "::: note\n> q\n:::\ntext after", ["\n", "\n", "\n"] },
        { "cont/quote/1blank", "::: note\n> q\n\n:::\ntext after", ["\n", "\n", "\n", "\n"] },
        { "cont/quote/2blanks", "::: note\n> q\n\n\n:::\ntext after", ["\n", "\n", "\n", "\n", "\n"] },
        // List with no blank line: omitted - the ":::" line lazy-continues the item paragraph.
        { "cont/list/1blank", "::: note\n- a\n\n:::\ntext after", ["\n", "\n", "\n", "\n"] },
        { "cont/list/2blanks", "::: note\n- a\n\n\n:::\ntext after", ["\n", "\n", "\n", "\n", "\n"] },
        // Footnote definition with no blank line: omitted - the ":::" line lazy-continues.
        { "cont/footnote/1blank", "::: note\n[^a]: def\n\n:::\ntext after", ["\n", "\n", "\n", "\n"] },
        { "cont/footnote/2blanks", "::: note\n[^a]: def\n\n\n:::\ntext after", ["\n", "\n", "\n", "\n", "\n"] },

        // ---------- Inside a footnote definition ----------
        // The definition sub-document emits its content's line endings; the unmarked blank line
        // and "text after" belong to the parent level.
        { "fn/para/1blank", "[^a]: para one\n\ntext after", ["\n", "\n"] },
        { "fn/para/2blanks", "[^a]: para one\n\n\ntext after", ["\n", "\n", "\n"] },
        { "fn/heading/0blank", "[^a]: # H\ntext after", ["\n"] },
        { "fn/heading/1blank", "[^a]: # H\n\ntext after", ["\n", "\n"] },
        { "fn/heading/2blanks", "[^a]: # H\n\n\ntext after", ["\n", "\n", "\n"] },
        { "fn/hr/0blank", "[^a]: ---\ntext after", ["\n"] },
        { "fn/hr/1blank", "[^a]: ---\n\ntext after", ["\n", "\n"] },
        { "fn/hr/2blanks", "[^a]: ---\n\n\ntext after", ["\n", "\n", "\n"] },
        { "fn/quote/0blank", "[^a]: > q\ntext after", ["\n"] },
        { "fn/quote/1blank", "[^a]: > q\n\ntext after", ["\n", "\n"] },
        { "fn/quote/2blanks", "[^a]: > q\n\n\ntext after", ["\n", "\n", "\n"] },
        { "fn/list/1blank", "[^a]: - a\n\ntext after", ["\n", "\n"] },
        { "fn/list/2blanks", "[^a]: - a\n\n\ntext after", ["\n", "\n", "\n"] },

        // Fenced code, table and container inside the definition: the sub-document parses them
        // exactly as it parses the same lines at top level, so the sequences match the top-level
        // rows above (fence R5, table D2b, container's three separations).
        { "fn/fence/0blank", "[^a]: ```\ncode\n```\ntext after", ["\n"] },
        { "fn/fence/1blank", "[^a]: ```\ncode\n```\n\ntext after", ["\n", "\n"] },
        { "fn/fence/2blanks", "[^a]: ```\ncode\n```\n\n\ntext after", ["\n", "\n", "\n"] },
        { "fn/table/0blank", "[^a]: | a |\n| - |\n| 1 |\ntext after", ["\n"] },
        { "fn/table/1blank", "[^a]: | a |\n| - |\n| 1 |\n\ntext after", ["\n", "\n"] },
        { "fn/table/2blanks", "[^a]: | a |\n| - |\n| 1 |\n\n\ntext after", ["\n", "\n", "\n"] },
        { "fn/container/0blank", "[^a]: ::: note\ninside\n:::\ntext after", ["\n", "\n", "\n"] },
        { "fn/container/1blank", "[^a]: ::: note\ninside\n:::\n\ntext after", ["\n", "\n", "\n", "\n"] },
        { "fn/container/2blanks", "[^a]: ::: note\ninside\n:::\n\n\ntext after", ["\n", "\n", "\n", "\n", "\n"] },

        // Indented code cannot start on the definition's own line, so the block goes on the
        // definition's next line and the definition's own line ending is one separation more
        // than the top-level row (D3a still applies to the code block itself).
        { "fn/indent/0blank", "[^a]:\n    code\ntext after", ["\n", "\n"] },
        { "fn/indent/1blank", "[^a]:\n    code\n\ntext after", ["\n", "\n", "\n"] },
        { "fn/indent/2blanks", "[^a]:\n    code\n\n\ntext after", ["\n", "\n", "\n", "\n"] },
    };

    [Theory]
    [MemberData(nameof(SeparatorMatrixData))]
    public void SeparatorAfterBlock_Matrix(string caseName, string input, string[] expectedSeparators)
    {
        var actual = SeparatorValues(input);
        Assert.Equal(expectedSeparators, actual);
    }

    // ---------------------------------------------------------------------
    // Boundary-position tests: where the separators land relative to the
    // synthetic boundary tokens (ListEnd) and container transitions.
    // ---------------------------------------------------------------------

    [Fact]
    public void BlockquoteEndingAtConstructLine_EmitsItsClosingNewline()
    {
        // The quote ends at the list marker line (no lazy continuation after a heading-style
        // construct boundary): the quoted line's ending is the quote sub-document's last token,
        // landing between the quote's content and the list.
        var (tokens, _, _) = MarkdownTokenizerTestBase.Tokenize("> q\n- a\n");

        int listStart = tokens.FindIndex(t => t.TokenType == MarkdownTokenType.ListStart);
        Assert.True(listStart >= 2, "expected a ListStart after the quote content");
        Assert.Equal(MarkdownTokenType.ParagraphBlockEnd, tokens[listStart - 2].TokenType);
        Assert.Equal(MarkdownTokenType.Text, tokens[listStart - 1].TokenType);
        Assert.Equal(Nl, tokens[listStart - 1].Value);
    }

    [Fact]
    public void ListTwoItems_EmitsItemClosingNewlineAndEndOfStreamNewline()
    {
        // Tight list: the first item's closing line ending separates the items (owned by the
        // item sub-document), and the last item's closing line ending is emitted at end of
        // stream (R7 - end of stream is not special).
        var (tokens, _, _) = MarkdownTokenizerTestBase.Tokenize("- a\n- b\n");

        // The first UnorderedListItem is index 1 (after ListStart); find the second one.
        int secondItem = tokens.FindIndex(2, t => t.TokenType == MarkdownTokenType.UnorderedListItem);
        Assert.True(secondItem >= 2, "expected two list items");
        Assert.Equal(MarkdownTokenType.Text, tokens[secondItem - 1].TokenType);
        Assert.Equal(Nl, tokens[secondItem - 1].Value);

        // The last item's closing newline is emitted by the item sub-document's end-of-stream
        // flush (R7); ListEnd - a zero-value structural marker - follows it as the stream's
        // last token.
        Assert.Equal(MarkdownTokenType.ListEnd, tokens[^1].TokenType);
        Assert.Equal(MarkdownTokenType.Text, tokens[^2].TokenType);
        Assert.Equal(Nl, tokens[^2].Value);
    }

    [Fact]
    public void ListBlankLineAfterLastItem_BothSeparatorsLandBeforeListEnd()
    {
        // The item's closing newline is emitted by the item sub-document; the blank line's
        // newline belongs to the outer level, which emits it while the list is still open -
        // the list closes on the next content line. Both separators land before ListEnd
        // (a zero-value structural marker); no newline is buffered to reorder them.
        var (tokens, _, _) = MarkdownTokenizerTestBase.Tokenize("- a\n\ntext after");

        int listEnd = tokens.FindIndex(t => t.TokenType == MarkdownTokenType.ListEnd);
        Assert.True(listEnd >= 2, "expected a ListEnd");
        Assert.Equal(MarkdownTokenType.Text, tokens[listEnd - 1].TokenType);
        Assert.Equal(Nl, tokens[listEnd - 1].Value);
        Assert.Equal(MarkdownTokenType.Text, tokens[listEnd - 2].TokenType);
        Assert.Equal(Nl, tokens[listEnd - 2].Value);
        Assert.Equal(MarkdownTokenType.ParagraphBlockStart, tokens[listEnd + 1].TokenType);
    }

    [Fact]
    public void FootnoteTwoDefinitions_EmitsDefinitionClosingNewlines()
    {
        // The first definition's closing line ending lands between the definitions (its
        // sub-document flushes when the reader hands back the next definition's line); the
        // second definition's closing line ending is emitted at end of stream (R7).
        var (tokens, _, _) = MarkdownTokenizerTestBase.Tokenize("[^a]: one\n[^b]: two\n");

        int secondDef = tokens.FindIndex(1, t => t.TokenType == MarkdownTokenType.FootnoteDefinition);
        Assert.True(secondDef >= 1, "expected two footnote definitions");
        Assert.Equal(MarkdownTokenType.Text, tokens[secondDef - 1].TokenType);
        Assert.Equal(Nl, tokens[secondDef - 1].Value);

        Assert.Equal(MarkdownTokenType.Text, tokens[^1].TokenType);
        Assert.Equal(Nl, tokens[^1].Value);
    }

    [Fact]
    public void FootnoteDefinitionContent_BlockConstructsKeepTheirOwnType()
    {
        // The definition hands its continuation lines to the sub-document unmodified, so the
        // blocks inside it parse as those blocks: not as mangled text, and not folded into the
        // definition's own paragraph.
        var (tokens, _, _) = MarkdownTokenizerTestBase.Tokenize("[^a]: ```\ncode\n```\n");
        Assert.Contains(tokens, t => t.TokenType == MarkdownTokenType.CodeBlock);

        (tokens, _, _) = MarkdownTokenizerTestBase.Tokenize("[^a]: | a |\n| - |\n| 1 |\n");
        Assert.Contains(tokens, t => t.TokenType == MarkdownTokenType.Table);
        Assert.Equal(2, tokens.Count(t => t.TokenType == MarkdownTokenType.TableRow));

        (tokens, _, _) = MarkdownTokenizerTestBase.Tokenize("[^a]: ::: note\ninside\n:::\n");
        Assert.Contains(tokens, t => t.TokenType == MarkdownTokenType.CustomContainer);

        // Indented code needs a block that ends first: on the definition's own line the indent
        // would be the definition's content start, and a blank line there ends the definition.
        (tokens, _, _) = MarkdownTokenizerTestBase.Tokenize("[^a]: # H\n    code\n");
        Assert.Contains(tokens, t => t.TokenType == MarkdownTokenType.IndentedCodeBlock);
    }

    [Fact]
    public void NestedListInterruptingParagraph_KeepsSoftBreak()
    {
        // The soft break a nested list interrupts the item's paragraph with is kept: the
        // item's paragraph flows into the nested list with its newline in the stream.
        // Expected separators: the soft break (after "one"), the inner item's closing newline
        // (after "nested"), and the outer last item's closing newline at end of stream (R7).
        var (tokens, _, _) = MarkdownTokenizerTestBase.Tokenize("- one\n  - nested\n- two\n");

        Assert.Equal([Nl, Nl, Nl], SeparatorValues("- one\n  - nested\n- two\n"));

        // The soft break lands between the item paragraph's end and the nested ListStart.
        int nestedListStart = tokens.FindIndex(1, t => t.TokenType == MarkdownTokenType.ListStart);
        Assert.True(nestedListStart >= 2, "expected a nested ListStart");
        Assert.Equal(MarkdownTokenType.ParagraphBlockEnd, tokens[nestedListStart - 2].TokenType);
        Assert.Equal(MarkdownTokenType.Text, tokens[nestedListStart - 1].TokenType);
        Assert.Equal(Nl, tokens[nestedListStart - 1].Value);
    }

    // ---------------------------------------------------------------------
    // R7 - end of stream is not special.
    // ---------------------------------------------------------------------

    [Fact]
    public void EndOfStream_TrailingNewlinesAreEmitted()
    {
        // A document's trailing newlines are emitted like any others: the paragraph's own
        // closing break plus both blank lines.
        Assert.Equal([Nl, Nl, Nl], SeparatorValues("text\n\n\n"));
    }

    [Fact]
    public void FencedCodeAtEndOfStream_EmitsTheClosingLineEnding()
    {
        // The fence section is internally consumed (R5): the opening fence's ending is eaten
        // by the fence parser and the last content line's ending is trimmed from the content
        // (StripFinalLineFeed). The closing fence's line ending is separation and is emitted
        // at end of stream like any others (R7).
        Assert.Equal([Nl], SeparatorValues("```\ncode\n```\n"));
    }

    // ---------------------------------------------------------------------
    // R2 - CRLF normalizes to \n; no \r ever appears in the stream.
    // ---------------------------------------------------------------------

    [Fact]
    public void CrlfInput_NormalizesToLfSeparators()
    {
        var (tokens, _, _) = MarkdownTokenizerTestBase.Tokenize("para one\r\n\r\npara two\r\n");

        Assert.Equal([Nl, Nl, Nl], SeparatorValues("para one\r\n\r\npara two\r\n"));
        Assert.DoesNotContain(tokens, t => t.Value.Contains('\r'));
    }

    // ---------------------------------------------------------------------
    // Line-fidelity property (spec section 9.2): every input line ending
    // appears in the stream exactly once - none silently lost, none invented.
    // Section-internal newlines are not lost either: paragraph soft breaks
    // and code content line endings stay inside their tokens. The only
    // dropped class is the table row grid (D2b/R5): a table with T line
    // endings inside drops T-1 of them; its last line ending is separation.
    //
    // Language fenced-code documents are deliberately absent: the harness
    // discards their sub-tokens through no-op handlers, so content line
    // endings never reach TokenText. Fences are covered by the matrix and
    // the end-of-stream tests, which count separator tokens only.
    // ---------------------------------------------------------------------
    public static TheoryData<string, int> LineFidelityCorpus { get; } = new()
    {
        // No tables and no fences: stream newline count == input newline count. The fence
        // entry carries the documented section-internal losses (R5): the fence's
        // opening-fence and last-content-line endings never reach the stream.
        { "# Title\n\n> quoted\n\n- item one\n- item two\n\n```\nint x;\n```\n", 8 },
        { "para one\npara two\n", 2 },
        { "> one\n> two\n", 2 },
        { "    a\n    b\n", 2 },
        { "- a\n- b\n- c\n", 3 },
        { "::: note\ninside\nmore\n:::\n", 4 },
        { "# H\n\ntext\n", 3 },
        { "> q\n\n- a\n", 3 },
        { "text\n\n\n", 3 },
        // Tables: minus the dropped row-structure newlines (rows - 1 per table).
        { "| a |\n| - |\n| 1 |\n| 2 |\n\ntext\n", 3 },
        { "| a |\n| - |\n| 1 |\n\n| b |\n| - |\n| 2 |\n", 3 },
    };

    [Theory]
    [MemberData(nameof(LineFidelityCorpus))]
    public void LineFidelity_EveryInputNewlineAppearsExactlyOnce(string input, int expectedNewlinesInStream)
    {
        var (tokens, _, _) = MarkdownTokenizerTestBase.Tokenize(input);
        string streamText = TokenText(tokens);

        int inputNewlines = input.Count(c => c == '\n');
        int streamNewlines = streamText.Count(c => c == '\n');

        Assert.Equal(expectedNewlinesInStream, streamNewlines);
        // Sanity: the expectation itself is derived from the input, never invented.
        Assert.True(streamNewlines <= inputNewlines, "the contract never invents a newline");
    }

    // ---------------------------------------------------------------------
    // Console concatenation (spec section 9.3 / section 4.1): writing only
    // token values reproduces the input's line structure - blank lines
    // preserved, no glued blocks, zero block-specific code.
    // ---------------------------------------------------------------------
    // Language fenced-code documents are absent here too: their content
    // sub-tokens are discarded by the harness, so the concatenated text
    // cannot show them. Indented code content is plain Text tokens and is
    // captured.
    public static TheoryData<string, string> ConsoleConcatenationCorpus { get; } = new()
    {
        { "# Title\n\npara\n", "Title\n\npara\n" },
        { "> q\n\n- a\n- b\n", "q\n\na\nb\n" },
        { "para\n\n---\n\npara two\n", "para\n\n---\n\npara two\n" },
        { "    code\n", "code\n" },
    };

    [Theory]
    [MemberData(nameof(ConsoleConcatenationCorpus))]
    public void ConsoleConcatenation_PreservesLineStructure(string input, string expectedConcatenation)
    {
        var (tokens, _, _) = MarkdownTokenizerTestBase.Tokenize(input);
        string concatenated = TokenText(tokens);

        Assert.Equal(expectedConcatenation, concatenated);
        // The executable form of the line-structure promise: one newline per input line ending.
        Assert.Equal(input.Count(c => c == '\n'), concatenated.Count(c => c == '\n'));
    }
}