using System.Text;
using NTokenizers.C;
using NTokenizers.Core;
using NTokenizers.Cpp;
using NTokenizers.CSharp;
using NTokenizers.Css;
using NTokenizers.Generic;
using NTokenizers.Go;
using NTokenizers.Html;
using NTokenizers.Java;
using NTokenizers.Json;
using NTokenizers.Kotlin;
using NTokenizers.Markdown.Metadata;
using NTokenizers.Python;
using NTokenizers.Rust;
using NTokenizers.Sql;
using NTokenizers.Swift;
using NTokenizers.Toml;
using NTokenizers.Typescript;
using NTokenizers.Xml;
using NTokenizers.Yaml;

namespace NTokenizers.Markdown;

/// <summary>
/// A streaming tokenizer for Markdown/markdown constructs using a character-by-character state machine.
/// </summary>
/// <remarks>
/// The public <see cref="Create"/> factory returns the top-level tokenizer (depth 0). The
/// content of a blockquote is streamed by a nested instance at one deeper level (see the
/// internal constructor): at each line start the blockquote decision table runs first,
/// assigning the line's blockquote markers by depth; the remaining content is parsed as a
/// full markdown sub-document (paragraphs, headings, lists, code blocks, tables, and
/// nested blockquotes). The content of a custom container is streamed by a nested instance
/// in container mode: at each line start a bare <c>:::</c> closing-fence line ends the
/// instance and is left to the tokenizer that opened the container.
/// </remarks>
public sealed class MarkdownTokenizer : BaseMarkdownTokenizer
{
    /// <summary>
    /// Create a new top-level instance of MarkdownTokenizer.
    /// </summary>
    /// <returns></returns>
    public static MarkdownTokenizer Create() => new();

    /// <summary>
    /// Initializes a new top-level MarkdownTokenizer instance.
    /// </summary>
    public MarkdownTokenizer() : this(depth: 0)
    {
    }

    /// <summary>
    /// Initializes a MarkdownTokenizer instance. A depth of 0 is the top-level document; a
    /// depth of N means this tokenizer runs as the content of the N-th nested blockquote.
    /// Each line start is first offered to the blockquote decision table, which assigns the
    /// line's blockquote markers by depth (marker K of a line belongs to nesting level K);
    /// the remaining content is parsed as a full markdown sub-document.
    /// </summary>
    /// <param name="depth">The blockquote nesting depth (0 for the top-level document).</param>
    /// <param name="dropClosingNewline">When set, this instance runs as a content sub-document
    /// (a list item or a custom container) and drops the sub-document's own closing line break:
    /// the paragraph's held soft break at end of stream is consumed but not emitted. A list item
    /// or container renders as a box that already closes on a fresh line, so the terminating line
    /// must not appear inside the box (it would show as a trailing blank line in console output).</param>
    /// <param name="inListItemContent">When set, this instance runs as a list item's content
    /// sub-document (see the <paramref name="dropClosingNewline"/> note above).</param>
    /// <param name="containerMode">When set, this instance runs as a custom container's content
    /// sub-document: at each line start a bare <c>:::</c> closing-fence line (when no container
    /// is open at this level) ends the instance and is left to the tokenizer that opened the
    /// container.</param>
    internal MarkdownTokenizer(int depth, bool dropClosingNewline = false, bool inListItemContent = false, bool containerMode = false)
    {
        _depth = depth;
        _dropClosingNewline = dropClosingNewline;
        _inListItemContent = inListItemContent;
        _containerMode = containerMode;
    }

    // The blockquote nesting depth: 0 for the top-level document, N for the content of the
    // N-th nested blockquote. Marker K of an input line belongs to nesting level K.
    private readonly int _depth;

    // Set on a list item's content sub-document: the item's own closing line break is
    // consumed but not emitted at end of stream (see ParseAsync end-of-stream flush).
    private readonly bool _dropClosingNewline;

    // Set on a list item's content sub-document: drops the soft break a nested list
    // interrupts the item's paragraph with, so the item's paragraph flows directly into
    // the nested list.
    private readonly bool _inListItemContent;

    // Set on a custom container's content sub-document: at each line start a bare ':::'
    // closing-fence line ends this instance (the line is left to the tokenizer that opened
    // the container), unless a container opened at this level is waiting for its closing
    // line (see _containerOpen). An unclosed container runs to end of stream.
    private readonly bool _containerMode;

    // A container opened at this level (its opening token was emitted and its content
    // sub-document ran) is waiting for its closing fence line. When this level meets the
    // closing line (a bare ':::'), it consumes it as the container's close: the closing
    // fence emits no token of its own.
    private bool _containerOpen;

    // Per-line guard for the container closing-fence check (see _containerMode): the check
    // runs once per line, at the line start, before the line's characters are consumed. It
    // is reset every time this level processes a '\n' or a line-start construct consumed the
    // line ending itself.
    private bool _containerFenceChecked;

    // One marker chain is stripped per input line, at each nesting level. It starts true so
    // the trigger line's remainder goes straight to the normal line-start grammar, and it is
    // reset to false every time this level processes a '\n' (or a line-start construct left
    // it at a line start), so the next line's start is re-offered to the decision table.
    private bool _prefixConsumedThisLine = true;

    private bool _atLineStart = true;
    private BlockContext _block = BlockContext.None;
    private bool _pendingSoftBreak;
    private bool _listItemOwnsLineBreak;
    private bool _listItemHasNormalizedTabPadding;

    // The open list, if any. The line-start check keeps appending compatible items and
    // closes the list at the first line that does not belong to it.
    private ListState _listState = ListState.None;

    // The ordered list delimiter ('.' or ')') of the open list.
    private char _listDelimiter;

    private enum ListState
    {
        None,
        Unordered,
        Ordered
    }

    // The open block context. None and Paragraph are mutually exclusive, so a single enum
    // tracks them instead of several booleans. An indented code block is not tracked here:
    // its content is consumed by the IndentedCodeBlockContentTokenizer.
    private enum BlockContext
    {
        None,
        Paragraph
    }

    private enum ListKind
    {
        None,
        Unordered,
        Ordered
    }

    /// <summary>
    /// The result of classifying a line start as a list marker (see
    /// <see cref="PeekListItem"/>).
    /// </summary>
    private sealed class ListClassification
    {
        public ListKind Kind { get; }
        public char Marker { get; }
        public int Number { get; }
        public int Digits { get; }
        public int MarkerStart { get; }
        public int MarkerColumn { get; }

        public ListClassification(ListKind kind, char marker = '\0', int number = 0, int digits = 0, int markerStart = 0, int markerColumn = 0)
        {
            Kind = kind;
            Marker = marker;
            Number = number;
            Digits = digits;
            MarkerStart = markerStart;
            MarkerColumn = markerColumn;
        }

        public static ListClassification None => new(ListKind.None);
    }

    /// <summary>
    /// Parses the input stream and emits markdown tokens via the OnToken callback.
    /// </summary>
    internal protected override async Task ParseAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            int peek = Peek();
            if (peek == -1) break;

            char c = (char)peek;

            // Try to parse special constructs at line start (headings, lists, fences, etc.).
            // An indented code line (>= 4 spaces) is checked first because it begins with
            // whitespace, and it cannot interrupt a paragraph. Line-start constructs (which
            // allow up to 3 spaces of indentation) are checked afterwards.
            if (_atLineStart)
            {
                // Container content: at each line start, before the line's characters are
                // consumed, a bare ':::' closing-fence line ends this instance and is left
                // to the tokenizer that opened the container - unless a container opened at
                // this level is waiting for its closing line, which the line-start construct
                // chain consumes instead.
                if (_containerMode && !_containerFenceChecked)
                {
                    _containerFenceChecked = true;
                    if (!_containerOpen && IsContainerClosingFenceLine())
                    {
                        break;
                    }
                }

                // Blockquote content: the line is first offered to the blockquote decision
                // table, which strips this level's marker prefix or ends the quote (line left
                // untouched for the outer tokenizer).
                if (_depth > 0 && !_prefixConsumedThisLine)
                {
                    // A container this level opened is waiting for its closing fence: a bare
                    // ':::' line is that closing fence and goes to the line-start construct
                    // chain below, which consumes it. The container's content sub-document
                    // already stripped this level's markers from the line through its filtered
                    // reader, so the decision table - which would end the quote on an unmarked
                    // construct line - must not run on it.
                    bool containerCloseLine = _containerOpen && IsContainerClosingFenceLine();
                    if (!containerCloseLine)
                    {
                        if (!await TryHandleBlockquoteLineStartAsync())
                        {
                            break; // The quote is ended; the outer tokenizer takes over this line.
                        }

                        // The decision table consumed this line's prefix, so the character captured
                        // at the top of the loop is stale; re-sync it with the stream.
                        peek = Peek();
                        if (peek == -1)
                        {
                            break;
                        }

                        c = (char)peek;
                    }
                }

                // Sibling item of an open list: a list marker of the same kind (and, for
                // ordered lists, the same delimiter). The leading whitespace of the line (if
                // any) is already buffered; the stream sits at the first content character.
                // Any other non-whitespace line ends the open list first. A blank line does
                // not close the list — the whitespace is emitted as a Text token on the
                // parent level and the list stays open.
                if (_listState != ListState.None && !char.IsWhiteSpace(c))
                {
                    // A thematic break is a block construct, not a list item: it must not be
                    // claimed by the sibling item logic (which would read its first two
                    // characters as a nested marker). A break never belongs to the open list,
                    // so close the list first; the line-start chain then parses the break.
                    // A line indented by four or more columns is not a break (it is indented
                    // code or a lazy continuation), so the break check respects the same
                    // three-column limit as the line-start constructs.
                    if (CountLeadingIndentColumns() < 4 && TryScanThematicBreak(out _, out _, out _))
                    {
                        await EmitListEndAsync();
                        goto ProcessLineStartConstruct;
                    }

                    bool closesListAtOutdent = _depth == 0 && CountLeadingIndentColumns() < 4;
                    if (_depth == 0 && CountLeadingIndentColumns() >= 4)
                    {
                        goto ProcessLineStartConstruct;
                    }
                    if (_depth > 0 || closesListAtOutdent)
                    {
                        bool parsedSibling = await TryParseSiblingListItemAsync();
                        if (!parsedSibling)
                        {
                            await EmitListEndAsync();
                        }
                        else
                        {
                            // Eat the item's trailing line break, exactly as the line-start
                            // construct path does, so only real blank lines surface as Text.
                            bool ateNewline = false;
                            bool listItemOwnsLineBreak = _listItemOwnsLineBreak;
                            _listItemOwnsLineBreak = false;
                            if (!listItemOwnsLineBreak && Peek() == '\r')
                                Read();
                            if (!listItemOwnsLineBreak && Peek() == '\n')
                            {
                                Read();
                                ateNewline = true;
                            }
                            if (_depth > 0 || ateNewline)
                                _prefixConsumedThisLine = false;
                            _containerFenceChecked = false;
                            continue;
                        }
                    }
                }

            ProcessLineStartConstruct:
                // Indented (>= 4 spaces) code line at the top level. It cannot interrupt a
                // paragraph, so it is only started when no paragraph is open. The content is
                // streamed through the inline handler pipe by the content tokenizer.
                if (_block != BlockContext.Paragraph && await TryStartIndentedCodeBlockAsync())
                {
                    continue;
                }

                // A line-start construct allows at most three columns of indentation. When
                // the first non-whitespace character is about to be processed the leading
                // whitespace is still buffered, so the indent can be measured here. A line
                // indented by four or more columns is not a line-start construct: with a
                // paragraph open it is a lazy continuation line (handled below) and with no
                // paragraph open it simply cannot start a construct.
                if (!char.IsWhiteSpace(c) && CountLeadingIndentColumns() < 4 && await TryParseLineStartConstructAsync())
                {
                    // A line-start block construct (list, fence, ...) terminates an open
                    // paragraph. Close it after the construct; for headings the paragraph is
                    // already closed before the heading token is emitted (see
                    // TryParseHeadingAsync), so this is a no-op in that case.
                    // CloseParagraph flushes the held soft break (the paragraph's closing
                    // newline) as a Text("\n") separator after the PEnd.
                    await CloseParagraphAsync();
                    _pendingSoftBreak = false;

                    //Eat newline after line-start construct
                    bool ateNewline = false;
                    bool listItemOwnsLineBreak = _listItemOwnsLineBreak;
                    _listItemOwnsLineBreak = false;
                    if (!listItemOwnsLineBreak && Peek() == '\r')
                    {
                        Read();
                    }
                    if (!listItemOwnsLineBreak && Peek() == '\n')
                    {
                        Read();
                        ateNewline = true;
                    }

                    _atLineStart = true;
                    // After a line-start construct the stream sits at a line start. In blockquote
                    // mode the construct may have consumed the line ending itself, in which case
                    // this level never processed a '\n'; reset the per-line prefix flag
                    // unconditionally so the next line is re-offered to the decision table.
                    if (_depth > 0 || ateNewline)
                    {
                        _prefixConsumedThisLine = false;
                    }

                    // The same applies to the container closing-fence guard: a construct may
                    // have consumed the line ending itself (a code fence eats its own closing
                    // line break), so the guard is reset unconditionally.
                    _containerFenceChecked = false;

                    continue;
                }
            }

            // First non-whitespace character of a non-block line: opens a paragraph, or
            // continues an open one (flushing a held soft line break).
            if (_atLineStart && !char.IsWhiteSpace(c))
            {
                _atLineStart = false;

                if (_block == BlockContext.Paragraph)
                {
                    if (_pendingSoftBreak)
                    {
                        _pendingSoftBreak = false;
                        await _onToken(new MarkdownToken(MarkdownTokenType.Text, "\n"));
                    }
                }
                else
                {
                    _pendingSoftBreak = false;
                    _block = BlockContext.Paragraph;
                    await _onToken(new MarkdownToken(MarkdownTokenType.ParagraphBlockStart, string.Empty));
                }
            }

            // Try inline constructs
            if (await TryParseInlineConstructAsync(c))
            {
                continue;
            }

            // Regular character - add to buffer
            Read();
            _buffer.Append(c);

            if (c == '\n')
            {
                if (_block == BlockContext.Paragraph)
                {
                    // Strip the trailing line break (and any preceding \r) from the line content.
                    _buffer.Length--;
                    if (_buffer.Length > 0 && _buffer[_buffer.Length - 1] == '\r')
                    {
                        _buffer.Length--;
                    }

                    var lineIsBlank = _atLineStart && AllWhiteSpace(_buffer.ToString());
                    if (lineIsBlank)
                    {
                        // A blank line ends the paragraph. CloseParagraph flushes the held
                        // soft break (the paragraph's closing newline) as a Text("\n")
                        // separator, and the blank line's own line ending is emitted as
                        // well: the newline count is preserved (no normalization).
                        await CloseParagraphAsync();
                        _pendingSoftBreak = false;
                        await _onToken(new MarkdownToken(MarkdownTokenType.Text, "\n"));
                        _buffer.Clear();
                    }
                    else
                    {
                        // A non-blank line within the paragraph; its break is a pending soft break.
                        _pendingSoftBreak = true;
                        await EmitTextAsync();
                    }
                }
                else
                {
                    // Not in a paragraph: keep the line break as plain text (baseline behavior).
                    _pendingSoftBreak = false;
                    await EmitTextAsync();
                }
                _atLineStart = true;
                _prefixConsumedThisLine = false;
                _containerFenceChecked = false;
            }

            //Emit words to keep the streaming character of the tokenizer.
            if (!_atLineStart && c == ' ' && _buffer.Length > 1)
            {
                await EmitTextAsync();
            }
        }

        // End of stream: emit any remaining text; a paragraph still open at EOF ends with
        // the last line (CloseParagraph flushes a held soft break, i.e. the document's
        // trailing newline, as a Text("\n") separator after the PEnd); an open list is
        // closed as well.
        await EmitTextAsync();
        // A list item's content sub-document consumes the item's own closing line break
        // without emitting it: a list item renders as a box that already closes on a fresh
        // line, so the terminating line must not appear inside the box (it would show as a
        // trailing blank line in console output). The held soft break at this point is the
        // item's closing newline, so dropping it before CloseParagraph suppresses the
        // trailing Text("\n") inside the item. In-item paragraph separators are unaffected:
        // they are flushed by CloseParagraph at the blank line that precedes them, before
        // end of stream.
        if (_dropClosingNewline)
        {
            _pendingSoftBreak = false;
        }
        await CloseParagraphAsync();
        _pendingSoftBreak = false;
        await EmitListEndAsync();
    }

    /// <summary>
    /// Ends the open paragraph (if any) by emitting a ParagraphBlockEnd token.
    /// Called when a blank line, a line-start construct, or end of stream terminates the paragraph.
    /// A held soft line break (the paragraph's closing newline) is flushed after the PEnd as
    /// a Text("\n") separator: a newline at a paragraph boundary is emitted after the PEnd,
    /// so it can never render as an in-paragraph soft break, and no newline of the input
    /// is ever dropped from the stream.
    /// </summary>
    private async Task CloseParagraphAsync()
    {
        if (_block == BlockContext.Paragraph)
        {
            _block = BlockContext.None;
            await _onToken(new MarkdownToken(MarkdownTokenType.ParagraphBlockEnd, string.Empty));
            if (_pendingSoftBreak)
            {
                _pendingSoftBreak = false;
                await _onToken(new MarkdownToken(MarkdownTokenType.Text, "\n"));
            }
        }
    }

    /// <summary>
    /// Attempts to start an indented code block on the current (line-start) position when the
    /// line begins with four or more columns of indentation (spaces or tabs) followed by
    /// non-blank content. Returns true when a block was started and the block content was
    /// streamed through the inline handler pipe, so the loop can continue with the line after
    /// the block. A block is never started while a paragraph is open (an indented code block
    /// cannot interrupt a paragraph) and a blank line does not open a block on its own. The
    /// line itself is left in the stream: the content tokenizer reads it as the first block
    /// line.
    /// </summary>
    private async Task<bool> TryStartIndentedCodeBlockAsync()
    {
        // Classify the line at the current position without consuming it; only an indented
        // content line starts a block.
        if (IndentedCodeBlockContentTokenizer.PeekCurrentLineKind(this) != IndentedCodeBlockContentTokenizer.LineStart.IndentedContent)
        {
            return false;
        }

        await EmitTextAsync();
        _pendingSoftBreak = false;

        // Open the block: the token is emitted with its metadata; the block content is
        // streamed as plain Text tokens when the client handler calls
        // metadata.ParseInlinesAsync. The post-emit work (the continue below) runs
        // right after the awaited emit.
        await _onToken(new MarkdownToken(MarkdownTokenType.IndentedCodeBlock, string.Empty,
            new IndentedCodeBlockMetadata(Reader, Bob, _lookaheadBuffer)));
        return true;
    }

    /// <summary>
    /// The blockquote decision table, evaluated at the start of each input line while this
    /// tokenizer runs as blockquote content (see the internal constructor). The line is
    /// examined without consuming it until a decision is made:
    /// <list type="number">
    /// <item>Markers are assigned by depth: marker K belongs to nesting level K, so this
    /// level (depth <c>_depth</c>) continues only when the line carries at least <c>_depth</c>
    /// markers (each: up to three columns of spaces or tabs, then <c>&gt;</c> plus an optional
    /// single space). The prefix decides membership, never the remainder: this level's
    /// markers are consumed and any excess stays in the remainder and opens deeper nested
    /// quotes; the remainder is then parsed by this level's grammar, so a list marker or
    /// other line-start construct in the remainder opens its block inside the quote and
    /// interrupts an open quoted paragraph there. With fewer markers: a valid lazy
    /// continuation (a paragraph is open and the remainder is plain content) consumes them
    /// as decoration; otherwise this level ends and the line is left for the outer
    /// tokenizer.</item>
    /// <item>A blank line (no prefix) closes the paragraph and ends the quote. The blank
    /// line is consumed to advance the stream but not emitted: a quote renders as a box
    /// that already closes on a fresh line, so the terminating line must not appear inside
    /// the box.</item>
    /// <item>An indented line (four or more columns, no prefix) ends the quote when no
    /// paragraph is open, so the outer tokenizer can start an indented code block.</item>
    /// <item>A line starting a line-start construct ends the quote, leaving the line untouched.</item>
    /// <item>Any other line is a lazy continuation while a paragraph is open and ends the
    /// quote otherwise.</item>
    /// </list>
    /// </summary>
    /// <returns>true when the prefix was stripped and the main loop should continue; false when
    /// the quote is ended and the line is left untouched in the stream for the outer tokenizer.</returns>
    private async Task<bool> TryHandleBlockquoteLineStartAsync()
    {
        // Row 1: walk the marker chain without consuming it. 'stop' marks the end of this
        // level's _depth-th marker so a line carrying more markers leaves the excess in
        // the remainder to open deeper nested quotes.
        int markers = 0;
        int end = 0;
        int stop = 0;
        while (true)
        {
            int col = 0;
            int pos = end;
            while ((PeekAhead(pos) == ' ' || PeekAhead(pos) == '\t') && col < 4)
            {
                col += PeekAhead(pos) == '\t' ? 4 - (col % 4) : 1;
                pos++;
            }
            if (col >= 4 || PeekAhead(pos) != '>')
            {
                break;
            }
            pos++; // the '>'
            if (PeekAhead(pos) == ' ')
            {
                pos++; // the optional single space is part of the marker
            }
            markers++;
            end = pos;
            if (markers == _depth)
            {
                stop = end;
                break;
            }
        }

        if (markers >= _depth)
        {
            // The line carries this level's prefix, so it belongs to this level whatever the
            // remainder holds: strip only its _depth markers (any excess stays in the
            // remainder to open deeper nested quotes) and let the line-start grammar parse
            // the remainder inside the quote. A list marker or other construct in the
            // remainder interrupts an open quoted paragraph there instead of ending the
            // quote (issue #73: a quoted list is part of the quote's sub-document, not a
            // sequence of one-line quotes).
            await EmitTextAsync();
            for (int i = 0; i < stop; i++)
            {
                Read();
            }
            _prefixConsumedThisLine = true;
            return true;
        }

        // Markers < depth: the markers belong to the outer levels. A valid lazy
        // continuation consumes them as decoration; otherwise this level ends and the
        // line is left untouched for the outer tokenizer. This must not fall through to
        // rows 2-5: a blank remainder or line-start construct is not a lazy continuation,
        // so row 5 would wrongly keep the paragraph open.
        if (markers > 0)
        {
            bool lazy = _block == BlockContext.Paragraph
                && IndentedCodeBlockContentTokenizer.PeekCurrentLineKind(this, end) == IndentedCodeBlockContentTokenizer.LineStart.Other
                && !WouldStartBlockquoteBreakingConstruct(end);
            if (lazy)
            {
                await EmitTextAsync();
                for (int i = 0; i < end; i++)
                {
                    Read();
                }
                _prefixConsumedThisLine = true;
                return true;
            }

            await CloseParagraphAsync();
            return false;
        }

        // Row 2: a blank line (no prefix) ends the quote. The paragraph is closed first. The
        // blank line is consumed to advance the stream but NOT emitted: a quote renders as a
        // box that already closes on a fresh line, so the terminating blank line must not
        // appear inside the box (it would show as a trailing blank line in console output).
        if (IndentedCodeBlockContentTokenizer.PeekCurrentLineKind(this) == IndentedCodeBlockContentTokenizer.LineStart.Blank)
        {
            _pendingSoftBreak = false;
            await CloseParagraphAsync();

            IndentedCodeBlockContentTokenizer.ReadLineText(this);
            await EmitTextAsync();
            return false;
        }

        // Row 3: an indented (four or more columns) content line without a prefix ends the
        // quote when no paragraph is open; the outer tokenizer starts an indented code block.
        // With a paragraph open it is a lazy continuation line (fall through to the regular
        // paragraph logic below).
        if (IndentedCodeBlockContentTokenizer.PeekCurrentLineKind(this) == IndentedCodeBlockContentTokenizer.LineStart.IndentedContent
            && _block != BlockContext.Paragraph)
        {
            return false;
        }

        // Row 4: a line that would start a line-start construct (same <4-column checks as the
        // top-level grammar) ends the quote; the line stays untouched for the outer scope.
        if (WouldStartBlockquoteBreakingConstruct())
        {
            return false;
        }

        // Row 5: any other line. A lazy continuation while a paragraph is open; otherwise the
        // quote ends and the line belongs to the outer scope. When the line is a lazy
        // continuation the decision is marked made so the table is not re-evaluated further
        // down the line (after its leading whitespace is buffered), which would otherwise
        // end the quote the moment the buffered content begins with a line-start construct.
        if (_block == BlockContext.Paragraph)
        {
            _prefixConsumedThisLine = true;
            return true;
        }

        return false;
    }

    /// <summary>
    /// Non-consumingly reports whether the line at the current (line-start) position,
    /// optionally starting <paramref name="offset"/> characters ahead, would begin a
    /// line-start construct: an ATX heading, a thematic break, a list marker, a code
    /// fence, a ::: custom container, or a table. The same character conditions as the
    /// consumer methods in <see cref="TryParseLineStartConstructAsync"/> are replicated here
    /// without reading from the stream, so a "quote ends" decision never disturbs the line.
    /// A leading blockquote marker is not part of this check: a line starting with <c>&gt;</c>
    /// is handled by the marker row of the decision table.
    /// </summary>
    private bool WouldStartBlockquoteBreakingConstruct(int offset = 0)
    {
        char first = PeekAhead(offset);
        if (first == ' ' || first == '\t')
        {
            return false;
        }

        if (first == '#')
        {
            // 1-6 '#' followed by space, tab, line ending, or end of stream.
            int level = 0;
            while (PeekAhead(level + offset) == '#' && level < 6)
            {
                level++;
            }

            char next = PeekAhead(level + offset);
            return next == ' ' || next == '\t' || next == '\n' || next == '\0';
        }

        if (IsThematicBreakMarker(first))
        {
            // A thematic break (any marker, spaces between) ends the quote.
            if (TryScanThematicBreak(out _, out _, out _, offset))
            {
                return true;
            }

            // An unordered list marker ('-' or '*' only): the character followed by a space.
            return first is '-' or '*' && PeekAhead(1 + offset) == ' ';
        }

        if (char.IsDigit(first))
        {
            // An ordered list marker: digits, a delimiter ('.' or ')'), then a space.
            int pos = 0;
            while (char.IsDigit(PeekAhead(pos + offset)))
            {
                pos++;
            }

            return (PeekAhead(pos + offset) == '.' || PeekAhead(pos + offset) == ')') && PeekAhead(pos + 1 + offset) == ' ';
        }

        if (first is '`' or '~')
        {
            return PeekAhead(1 + offset) == first && PeekAhead(2 + offset) == first;
        }

        if (first == ':')
        {
            return PeekAhead(1 + offset) == ':' && PeekAhead(2 + offset) == ':';
        }

        return first == '|';
    }

    /// <summary>
    /// Counts the leading indentation of the buffered leading whitespace in columns
    /// (a tab counts as the number of spaces to the next 4-column tab stop), stopping at
    /// the first non-whitespace character. The buffer holds exactly the leading whitespace
    /// of a line at the moment the first content character is processed.
    /// </summary>
    private int CountLeadingIndentColumns()
    {
        int columns = 0;
        for (int i = 0; i < _buffer.Length; i++)
        {
            char ch = _buffer[i];
            if (ch != ' ' && ch != '\t')
            {
                break;
            }
            columns += ch == '\t' ? 4 - (columns % 4) : 1;
        }
        return columns;
    }

    private static bool AllWhiteSpace(string s)
    {
        foreach (var ch in s)
        {
            if (!char.IsWhiteSpace(ch))
            {
                return false;
            }
        }
        return true;
    }

    private async Task<bool> TryParseLineStartConstructAsync()
    {
        if (await TryParseHeadingAsync()) return true;
        if (await TryParseHorizontalRuleAsync()) return true;
        if (await TryParseBlockquoteAsync()) return true;
        if (await TryParseListItemAsync()) return true;
        if (await TryParseCodeFence()) return true;
        if (await TryParseCustomContainerAsync()) return true;
        if (await TryParseFootnoteDefinitionAsync()) return true;
        if (await TryParseTableAsync()) return true;
        return false;
    }

    /// <summary>
    /// Attempts to parse a footnote definition <c>[^id]: content</c> at the current
    /// (line-start) position and emits a FootnoteDefinition token whose metadata carries
    /// the identifier and whose value is the definition content. The content spans the
    /// rest of the line plus continuation lines, and ends at a blank line or the next
    /// definition line; line endings within the content are kept as '\n'. The identifier
    /// is a non-empty run of letters, digits, '-' and '_'; anything else leaves the line
    /// to the regular grammar. Inside a blockquote the definition is recognized after the
    /// quote markers are stripped (the decision table runs first) and the markers are
    /// stripped from the content lines as well.
    /// </summary>
    private async Task<bool> TryParseFootnoteDefinitionAsync()
    {
        if (PeekAhead(0) != '[' || PeekAhead(1) != '^') return false;

        // Scan "[^id]:" without consuming it.
        var id = new StringBuilder();
        int pos = 2;
        while (true)
        {
            char c = PeekAhead(pos);
            if (c == ']') break;
            if (!BaseMarkdownTokenizer.IsFootnoteIdChar(c)) return false;
            id.Append(c);
            pos++;
        }
        if (id.Length == 0 || PeekAhead(pos + 1) != ':') return false;

        await EmitTextAsync();

        // Consume "[^id]:" and the spaces/tabs between the colon and the content
        // (decoration, like the list marker's trailing space).
        for (int i = 0; i <= pos + 1; i++)
        {
            Read();
        }
        while (Peek() == ' ' || Peek() == '\t')
        {
            Read();
        }

        // Read the content: the first line, then each following line until a blank line
        // or the next definition line ends the definition. The lines are read raw (quote
        // markers included) and stripped in one pass at the end.
        var content = new StringBuilder();
        ReadFootnoteDefinitionLine(content);

        while (true)
        {
            if (!TryConsumeFootnoteDefinitionLineEnding()) break; // end of stream
            // A blank line or the next definition line ends the definition; the content
            // stops at the last content line (the line ending just consumed is not part
            // of the value).
            if (IsFootnoteDefinitionTerminator()) break;
            content.Append('\n');
            ReadFootnoteDefinitionLine(content);
        }

        await _onToken(new MarkdownToken(MarkdownTokenType.FootnoteDefinition,
            StripQuoteMarkersFromLines(content.ToString(), _depth),
            new FootnoteMetadata(id.ToString())));
        return true;
    }

    // Reads one line of footnote definition content into the builder, up to (not including)
    // the line ending or end of stream.
    private void ReadFootnoteDefinitionLine(StringBuilder content)
    {
        while (true)
        {
            int peek = Peek();
            if (peek == -1 || peek == '\n' || peek == '\r') break;
            content.Append((char)Read());
        }
    }

    // Consumes the line ending ('\n' or '\r\n') at the current position. Returns false at
    // end of stream.
    private bool TryConsumeFootnoteDefinitionLineEnding()
    {
        if (Peek() == '\r') Read();
        if (Peek() == '\n')
        {
            Read();
            return true;
        }
        return false;
    }

    /// <summary>
    /// Reports whether the line at the current position ends a footnote definition: a blank
    /// line (possibly carrying quote markers) or the start of the next definition line. The
    /// line is examined without consuming it: when this tokenizer runs inside a blockquote,
    /// this level's marker chain is skipped first (as the decision table would strip it), so
    /// a prefixed definition line or a prefixed blank quote line terminates the definition.
    /// </summary>
    private bool IsFootnoteDefinitionTerminator()
    {
        int pos = 0;
        for (int level = 0; level < _depth; level++)
        {
            int column = 0;
            while (column < 4 && (PeekAhead(pos) == ' ' || PeekAhead(pos) == '\t'))
            {
                column += PeekAhead(pos) == '\t' ? 4 - (column % 4) : 1;
                pos++;
            }
            if (column >= 4 || PeekAhead(pos) != '>') break;
            pos++; // '>'
            if (PeekAhead(pos) == ' ') pos++;
        }

        char c = PeekAhead(pos);
        if (c == '\n' || c == '\r') return true; // a blank line

        if (c == '[' && PeekAhead(pos + 1) == '^')
        {
            int scan = pos + 2;
            while (BaseMarkdownTokenizer.IsFootnoteIdChar(PeekAhead(scan))) scan++;
            return scan > pos + 2 && PeekAhead(scan) == ']' && PeekAhead(scan + 1) == ':';
        }

        return false;
    }

    /// <summary>
    /// Strips up to <paramref name="depth"/> blockquote marker chains (up to three columns
    /// of spaces or tabs, then '<c>&gt;</c>', then an optional single space) from the start
    /// of each line of definition content. A line that does not carry the full marker chain
    /// is left untouched (a lazy continuation line). Line endings must already be
    /// normalized to '\n'.
    /// </summary>
    private static string StripQuoteMarkersFromLines(string text, int depth)
    {
        if (depth == 0) return text;

        var result = new StringBuilder(text.Length);
        int lineStart = 0;
        while (true)
        {
            int lineEnd = text.IndexOf('\n', lineStart);
            if (lineEnd < 0) lineEnd = text.Length;
            result.Append(StripQuoteMarkerChain(text, lineStart, lineEnd, depth));
            if (lineEnd >= text.Length) break;
            result.Append('\n');
            lineStart = lineEnd + 1;
        }
        return result.ToString();
    }

    private static string StripQuoteMarkerChain(string text, int start, int end, int depth)
    {
        int pos = start;
        for (int stripped = 0; stripped < depth; stripped++)
        {
            int markerStart = pos;
            int column = 0;
            while (pos < end && column < 4 && (text[pos] == ' ' || text[pos] == '\t'))
            {
                column += text[pos] == '\t' ? 4 - (column % 4) : 1;
                pos++;
            }
            if (column >= 4 || pos >= end || text[pos] != '>')
            {
                pos = markerStart; // the line does not carry this level's marker: keep it as written
                break;
            }
            pos++; // '>'
            if (pos < end && text[pos] == ' ') pos++;
        }
        return text.Substring(pos, end - pos);
    }

    private async Task<bool> TryParseHeadingAsync()
    {
        int level = 0;
        int pos = 0;

        // Count # characters
        while (PeekAhead(pos) == '#' && level < 6)
        {
            level++;
            pos++;
        }

        if (level == 0) return false;

        // Must be followed by space or newline
        char next = PeekAhead(pos);
        if (next != ' ' && next != '\t' && next != '\n' && next != '\0')
            return false;

        // An ATX heading interrupts a paragraph. Close any open paragraph before the
        // heading is emitted, so that the paragraph's end token precedes the heading's
        // tokens in the stream rather than wrapping it.
        await CloseParagraphAsync();
        _pendingSoftBreak = false;

        // Emit any pending text
        await EmitTextAsync();

        // Consume the # characters
        for (int i = 0; i < level; i++)
            Read();

        // Skip whitespace after #
        while (char.IsWhiteSpace((char)Peek()) && Peek() != '\n')
            Read();

        // Headings parse their content with heading-specific rules (the optional
        // closing sequence of '#' characters is stripped), so the dedicated heading
        // inline tokenizer is used instead of the generic inline tokenizer. The heading
        // content is streamed when the client handler calls metadata.ParseInlinesAsync;
        // the post-emit work (the return below) runs right after the awaited emit.
        await _onToken(new MarkdownToken(MarkdownTokenType.Heading, string.Empty,
            new HeadingMetadata(level, Reader, Bob, _lookaheadBuffer)));
        return true;
    }

    // Emits the CodeBlock container token with its metadata. The fence content is read
    // straight from the stream, bypassing the blockquote decision table. Inside a quote
    // that would leak the '>' markers into the code (and a prefixed closing fence would go
    // unrecognized), so the reader carried by the metadata is wrapped to strip this level's
    // markers while keeping them in the faithful text. The fence content is streamed when
    // the client handler calls metadata.ParseInlinesAsync; the post-emit work (the fence
    // newline consumption in TryParseCodeFence) runs right after the awaited emit.
    private async Task EmitCodeBlockAsync<TToken>(CodeBlockMetadata<TToken> metadata) where TToken : IToken
    {
        await _onToken(new MarkdownToken(MarkdownTokenType.CodeBlock, string.Empty, metadata));
    }

    /// <summary>
    /// Whether the character is a valid thematic break marker ('-', '*', or '_').
    /// </summary>
    private static bool IsThematicBreakMarker(char c) => c is '-' or '*' or '_';

    /// <summary>
    /// Scans the line at <paramref name="offset"/> as a potential thematic break without
    /// consuming it. A thematic break is a line consisting of three or more of the same
    /// marker character ('-', '*', or '_'), each optionally followed by any number of
    /// spaces, and nothing else before the line ending or end of stream.
    /// </summary>
    /// <remarks>
    /// The scan starts at the first content character of the line; every call site
    /// positions the stream (or <paramref name="offset"/>) at that character, so leading
    /// indentation is not part of the scan. When the line is a break,
    /// <paramref name="marker"/>, <paramref name="markers"/> and
    /// <paramref name="lineLength"/> (the number of characters after the offset to
    /// consume, up to but not including the line ending) are set.
    /// </remarks>
    private bool TryScanThematicBreak(out char marker, out int markers, out int lineLength, int offset = 0)
    {
        marker = '\0';
        markers = 0;
        lineLength = 0;

        char c = PeekAhead(offset);
        if (!IsThematicBreakMarker(c)) return false;

        // Walk the rest of the line: the same marker, or spaces between markers.
        int pos = 0;
        while (true)
        {
            char lookahead = PeekAhead(pos + offset);
            if (lookahead == c)
            {
                markers++;
                pos++;
            }
            else if (lookahead == ' ')
            {
                pos++;
            }
            else
            {
                break;
            }
        }

        // The line must end (line ending or end of stream) and carry at least three markers.
        char terminator = PeekAhead(pos + offset);
        if (markers < 3 || (terminator != '\r' && terminator != '\n' && terminator != '\0'))
            return false;

        marker = c;
        lineLength = pos;
        return true;
    }

    private async Task<bool> TryParseHorizontalRuleAsync()
    {
        if (!TryScanThematicBreak(out char marker, out int markers, out int lineLength))
            return false;

        bool hadOpenParagraph = _block == BlockContext.Paragraph;

        // Flush the buffered leading whitespace (and any other buffered content) before the
        // break, matching how a list item flushes its marker indentation. Outside a
        // paragraph the HTML writer drops this text; it is only content inside a paragraph.
        await EmitTextAsync();

        // Consume the break line up to (not including) the line ending; the main loop owns
        // the line ending (it re-arms _atLineStart and the blockquote decision table).
        for (int i = 0; i < lineLength; i++)
            Read();

        if (hadOpenParagraph)
        {
            await CloseParagraphAsync();
            _pendingSoftBreak = false;
        }

        await _onToken(new MarkdownToken(MarkdownTokenType.HorizontalRule, new string(marker, markers)));

        return true;
    }

    /// <summary>
    /// Attempts to parse a blockquote at the current (line-start) position. Consumes the
    /// blockquote marker ('>' + optional single space) and streams the blockquote content
    /// through the inline handler pipe.
    /// </summary>
    /// <remarks>
    /// The content is parsed by a nested <see cref="MarkdownTokenizer"/> at one deeper
    /// level, so the content is a full markdown sub-document: the content tokenizer reads
    /// until the grammar no longer fits a quoted line, then the call stack unwinds and the
    /// outer tokenizer's main loop takes the initiative back. Nesting is recursive through
    /// the same metadata pipe; a nested Blockquote token carries its own BlockquoteMetadata.
    /// <para>Documented simplifications (deviations from CommonMark):</para>
    /// <list type="alpha">
    /// <item>Setext headings are not supported (existing limitation).</item>
    /// <item>An indented line (>= 4 spaces) without a prefix and without an open
    /// sub-paragraph ends the quote; the outer scope turns it into an indented code block.</item>
    /// <item>A blank line without a prefix ends the quote; a blank quote line (prefix +
    /// whitespace only) is paragraph separation and keeps the quote open.</item>
    /// </list>
    /// </remarks>
    private async Task<bool> TryParseBlockquoteAsync()
    {
        if (Peek() != '>') return false;

        // A blockquote interrupts a paragraph ("foo\n> bar" is a closed paragraph followed
        // by a blockquote), so the paragraph's end token precedes the blockquote in the
        // stream - the same rule as for ATX headings.
        await CloseParagraphAsync();
        _pendingSoftBreak = false;

        await EmitTextAsync();
        Read(); // Consume >

        // Skip whitespace after >
        if (Peek() == ' ')
            Read();

        // The content is a full markdown sub-document parsed by a nested tokenizer at one
        // deeper level, so the quote it opens is level _depth + 1. The nested tokenizer
        // consumes the block's own closing line break without emitting it: a blockquote
        // renders as a box that already closes on a fresh line, so the terminating line
        // must not appear inside the box. The content is streamed when the client handler
        // calls metadata.ParseInlinesAsync; the post-emit work (the return below) runs
        // right after the awaited emit.
        await _onToken(new MarkdownToken(MarkdownTokenType.Blockquote, string.Empty,
            new BlockquoteMetadata(_depth + 1, Reader, Bob, _lookaheadBuffer)));

        return true;
    }

    // Classifies a line-start list marker without consuming it. Leading whitespace (up to
    // three columns) is skipped. Returns the list kind and, for ordered lists, the number
    // and delimiter ('.' or ')'); for unordered lists, the marker. Returns None when the
    // line does not start a list item. A marker must be followed by a single space (or,
    // for ordered items, by end of line).
    private ListClassification PeekListItem(int offset)
    {
        int pos = offset;
        int column = CountLeadingIndentColumns();
        if (column == 0)
        {
            while (column < 4 && (PeekAhead(pos) == ' ' || PeekAhead(pos) == '\t'))
            {
                column += PeekAhead(pos) == '\t' ? 4 - (column % 4) : 1;
                pos++;
            }
        }

        // Four or more columns of leading whitespace is indented code, not a list item.
        if (column >= 4)
        {
            return ListClassification.None;
        }

        int markerStart = pos;
        char c = PeekAhead(pos);

        if (c == '+' || c == '-' || c == '*')
        {
            char afterMarker = PeekAhead(pos + 1);
            if (afterMarker != ' ' && afterMarker != '\t' && afterMarker != '\r' && afterMarker != '\n' && afterMarker != '\0')
                return ListClassification.None;
            // A tab-separated run of asterisks is inline emphasis, not nested list markers.
            if (c == '*' && afterMarker == '\t' && PeekAhead(pos + 2) == '*')
                return ListClassification.None;
            // A list marker is a valid paragraph-interrupting line-start construct
            // (deviation from CommonMark: every unordered marker may interrupt a paragraph,
            // even one without content).
            return new ListClassification(ListKind.Unordered, marker: c, markerStart: markerStart, markerColumn: column);
        }

        if (char.IsDigit(c))
        {
            int digitStart = pos;
            int number = 0;
            // Ordered list markers are at most nine digits long; a run of ten or more
            // digits is not a list marker (the delimiter check below fails on the next
            // digit).
            while (char.IsDigit(PeekAhead(pos)) && pos - digitStart < 9)
            {
                number = number * 10 + (PeekAhead(pos) - '0');
                pos++;
            }
            int digits = pos - digitStart;

            char delimiter = PeekAhead(pos);
            if (delimiter is '.' or ')')
            {
                char after = PeekAhead(pos + 1);
                if (after == ' ' || after == '\t' || after == '\r' || after == '\n' || after == '\0')
                {
                    // A list marker is a valid paragraph-interrupting line-start construct
                    // (deviation from CommonMark: every start number may interrupt a
                    // paragraph, not only "1.").
                    return new ListClassification(ListKind.Ordered, marker: delimiter, number: number, digits: digits, markerStart: markerStart, markerColumn: column);
                }
            }
        }

        return ListClassification.None;
    }

    // Emits the ListStart for an open list that has no start token yet, remembering the
    // list kind and (for ordered lists) the delimiter.
    private async Task EmitListStartAsync(ListClassification item)
    {
        if (_listState == ListState.None)
        {
            bool isOrdered = item.Kind == ListKind.Ordered;
            _listState = isOrdered ? ListState.Ordered : ListState.Unordered;
            _listDelimiter = isOrdered ? item.Marker : '\0';
            await _onToken(new MarkdownToken(MarkdownTokenType.ListStart, string.Empty, new ListMetadata(isOrdered, Reader, Bob, _lookaheadBuffer)));
        }
    }

    private async Task EmitListEndAsync()
    {
        if (_listState != ListState.None)
        {
            await _onToken(new MarkdownToken(MarkdownTokenType.ListEnd, string.Empty, new ListMetadata(_listState == ListState.Ordered, Reader, Bob, _lookaheadBuffer)));
            _listState = ListState.None;
        }
    }

    // Starts a new item in an open list. The marker must match the open list kind (and,
    // for ordered lists, its delimiter). The leading whitespace (if any) is in the buffer
    // and is flushed as a Text token; the marker plus its trailing space are consumed from
    // the stream before the item content is parsed.
    private async Task<bool> TryParseSiblingListItemAsync()
    {
        ListClassification item = PeekListItem(0);
        if (item.Kind == ListKind.None)
        {
            return false;
        }

        bool compatible = item.Kind == ListKind.Unordered
            ? _listState == ListState.Unordered
            : _listState == ListState.Ordered && item.Marker == _listDelimiter;
        if (!compatible)
        {
            return false;
        }

        await EmitTextAsync();
        ConsumeMarker(item);
        await EmitListItemAsync(item);
        return true;
    }

    private async Task<bool> TryParseListItemAsync()
    {
        ListClassification item = PeekListItem(0);
        if (item.Kind == ListKind.None)
        {
            return false;
        }

        // A list is a block construct: it terminates an open paragraph. Close it before
        // emitting the list so the token order is ParagraphBlockEnd → ListStart → items.
        // A nested list (ordered or unordered) interrupts the item's paragraph the same way
        // a sibling item does: the newline the nested marker sits on is consumed, not emitted
        // as a separator, so the item's paragraph flows directly into the nested list (a list
        // item renders as a box that already closes on a fresh line). Drop the held soft break
        // before closing so CloseParagraph does not flush it as a Text("\n") separator.
        if (_inListItemContent && _block == BlockContext.Paragraph)
        {
            _pendingSoftBreak = false;
        }
        await CloseParagraphAsync();
        _pendingSoftBreak = false;

        await EmitListStartAsync(item);

        // Flush the leading indentation as text (decoration, not item content), then
        // consume the marker plus its trailing space, when present.
        await EmitTextAsync();
        ConsumeMarker(item);

        await EmitListItemAsync(item);
        return true;
    }

    // Consumes the list marker (and its trailing space, when present) from the stream.
    // Any leading whitespace (spaces/tabs) before the marker is also consumed.
    private void ConsumeMarker(ListClassification item)
    {
        // Consume leading whitespace (if any).
        while (Peek() == ' ' || Peek() == '\t')
        {
            Read();
        }

        // Consume the marker itself.
        int markerLen = item.Kind == ListKind.Ordered ? item.Digits + 1 : 1;
        for (int i = 0; i < markerLen; i++)
        {
            Read();
        }

        if (Peek() == ' ')
        {
            Read();
        }
        else if (Peek() == '\t')
        {
            _listItemHasNormalizedTabPadding = true;
            int column = item.MarkerColumn + markerLen;
            int tabWidth = 4 - (column % 4);
            Read();

            var normalizedPadding = new List<char>();
            for (int i = 1; i < tabWidth; i++)
            {
                normalizedPadding.Add(' ');
            }
            column += tabWidth;

            while (Peek() is ' ' or '\t')
            {
                char whitespace = (char)Read();
                int width = whitespace == '\t' ? 4 - (column % 4) : 1;
                for (int i = 0; i < width; i++)
                {
                    normalizedPadding.Add(' ');
                }
                column += width;
            }

            var remaining = _lookaheadBuffer.ToArray();
            _lookaheadBuffer.Clear();
            foreach (char whitespace in normalizedPadding)
            {
                _lookaheadBuffer.Enqueue(whitespace);
            }
            foreach (char buffered in remaining)
            {
                _lookaheadBuffer.Enqueue(buffered);
            }
        }
    }

    // Emits a list item token and streams its content through the inline token handler
    // pipe. The item token carries no value; the content follows as tokens. Inside a
    // blockquote the content is a full markdown sub-document too: the marker-aware
    // ListContentReader strips this level's quote markers at each line start, so
    // continuation lines (indented to the item's content offset) become item content
    // (a nested list nests inside the item), and lines that end the item (a sibling
    // marker, a scope-ending blank line) are handed back to this tokenizer as their
    // original source lines, prefix included, so the decision table strips them as usual.
    private async Task EmitListItemAsync(ListClassification item)
    {
        if (_depth == 0)
        {
            int contentOffset = GetListContentOffset(item);
            bool hasNormalizedTabPadding = _listItemHasNormalizedTabPadding;
            _listItemHasNormalizedTabPadding = false;


            // A preceding line-start scan (e.g. the thematic-break probe) may have buffered
            // the tail of the marker's line, including its line ending. If that tail carries
            // no content (only whitespace up to the line ending), drop it so the
            // ListContentReader reads the first content line from the source and strips its
            // indentation: a line ending consumed from the shared buffer would otherwise
            // desync the reader's line tracking. When the tail does carry content it is left
            // in the shared buffer for the item sub-document to read.
            bool tailIsBlank = _lookaheadBuffer.Count > 0;
            foreach (char buffered in _lookaheadBuffer)
            {
                if (buffered is not (' ' or '\t' or '\r' or '\n'))
                {
                    tailIsBlank = false;
                    break;
                }
            }

            bool startsAtLineStart;
            if (tailIsBlank && !hasNormalizedTabPadding)
            {
                _lookaheadBuffer.Clear();
                startsAtLineStart = true;
            }
            else
            {
                startsAtLineStart = _lookaheadBuffer.Count > 0 && (_lookaheadBuffer.Peek() == '\r' || _lookaheadBuffer.Peek() == '\n');
            }

            var reader = new ListContentReader(Reader, contentOffset, Bob, startsAtLineStart);

            // The item's content is a full markdown sub-document. It is streamed when the
            // client handler calls metadata.ParseInlinesAsync; the post-emit work (the
            // reader handoff below) runs right after the awaited emit.
            if (item.Kind == ListKind.Unordered)
            {
                await _onToken(new MarkdownToken(MarkdownTokenType.UnorderedListItem, string.Empty,
                    new ListItemMetadata(item.Marker, () => new MarkdownTokenizer(0, dropClosingNewline: true, inListItemContent: true), reader, Bob, _lookaheadBuffer)));
            }
            else
            {
                await _onToken(new MarkdownToken(MarkdownTokenType.OrderedListItem, string.Empty,
                    new OrderedListItemMetadata(item.Number, item.Marker, () => new MarkdownTokenizer(0, dropClosingNewline: true, inListItemContent: true), reader, Bob, _lookaheadBuffer)));
            }

            reader.Handoff(_lookaheadBuffer);
            _listItemOwnsLineBreak = true;
            return;
        }

        // Inside a quote the tail handling is the same as at the top level (the leading
        // scans may have buffered the marker's line tail; a blank tail is dropped so the
        // reader's line tracking stays in sync), with the quote depth added so the reader
        // strips this level's markers from the item's continuation lines.
        int quotedContentOffset = GetListContentOffset(item);
        bool quotedHasNormalizedTabPadding = _listItemHasNormalizedTabPadding;
        _listItemHasNormalizedTabPadding = false;

        bool quotedTailIsBlank = _lookaheadBuffer.Count > 0;
        foreach (char buffered in _lookaheadBuffer)
        {
            if (buffered is not (' ' or '\t' or '\r' or '\n'))
            {
                quotedTailIsBlank = false;
                break;
            }
        }

        bool quotedStartsAtLineStart;
        if (quotedTailIsBlank && !quotedHasNormalizedTabPadding)
        {
            _lookaheadBuffer.Clear();
            quotedStartsAtLineStart = true;
        }
        else
        {
            quotedStartsAtLineStart = _lookaheadBuffer.Count > 0 && (_lookaheadBuffer.Peek() == '\r' || _lookaheadBuffer.Peek() == '\n');
        }

        var quotedReader = new ListContentReader(Reader, quotedContentOffset, Bob, quotedStartsAtLineStart, _depth);

        // The item's content is a full markdown sub-document at depth 0: the reader has
        // already stripped the quote markers, so no decision table runs here.
        if (item.Kind == ListKind.Unordered)
        {
            await _onToken(new MarkdownToken(MarkdownTokenType.UnorderedListItem, string.Empty,
                new ListItemMetadata(item.Marker, () => new MarkdownTokenizer(0, dropClosingNewline: true, inListItemContent: true), quotedReader, Bob, _lookaheadBuffer)));
        }
        else
        {
            await _onToken(new MarkdownToken(MarkdownTokenType.OrderedListItem, string.Empty,
                new OrderedListItemMetadata(item.Number, item.Marker, () => new MarkdownTokenizer(0, dropClosingNewline: true, inListItemContent: true), quotedReader, Bob, _lookaheadBuffer)));
        }

        quotedReader.Handoff(_lookaheadBuffer);
        _listItemOwnsLineBreak = true;
    }

    private int GetListContentOffset(ListClassification item)
    {
        int markerWidth = item.Kind == ListKind.Ordered ? item.Digits + 1 : 1;
        return item.MarkerColumn + markerWidth + 1;
    }

    private async Task<bool> TryParseCodeFence()
    {
        char fenceChar = (char)PeekAhead(0);
        if (fenceChar is not ('`' or '~'))
            return false;

        // Count the opening fence run: a code fence is at least three consecutive
        // backtick or tilde characters (the two cannot be mixed).
        int fenceLength = 0;
        while (PeekAhead(fenceLength) == fenceChar)
        {
            fenceLength++;
        }

        if (fenceLength < 3)
            return false;

        // A code fence interrupts a paragraph, the same as an ATX heading or a list marker.
        // Close any open paragraph before the fence is emitted, so the paragraph's end token
        // (and its held soft break, flushed as Text("\n")) precedes the CodeBlock token in
        // the stream rather than wrapping it. This keeps the fence out of the paragraph
        // region, which would otherwise render the code block inside the <p> (invalid HTML),
        // and it places the paragraph's closing newline where it belongs: after the text it
        // terminates, before the fence.
        await CloseParagraphAsync();
        _pendingSoftBreak = false;

        await EmitTextAsync();

        // Consume the fence characters
        for (int i = 0; i < fenceLength; i++)
        {
            Read();
        }

        // Read language identifier
        var lang = new StringBuilder();
        while (Peek() != -1 && Peek() != '\r' && Peek() != '\n')
        {
            lang.Append((char)Read());
        }

        if (Peek() == '\r')
            Read();

        if (Peek() == '\n')
            Read();

        // The closing fence must use the same character and at least as many of it as
        // the opening fence, so the opening fence itself is the stop delimiter. The fence
        // content is streamed when the client handler calls metadata.ParseInlinesAsync;
        // the post-emit work below runs right after the awaited emit.
        await ParseCodeInlinesAsync(lang.ToString(), new string(fenceChar, fenceLength));

        // Consume the fence's own closing line break (if any): a code fence renders as a
        // unit that closes on a fresh line, so its terminating line break must not appear
        // in the token stream. A blank line that separates this fence from the next block
        // is still emitted as Text("\n") by the main loop.
        if (Peek() == '\r')
        {
            Read();
            if (Peek() == '\n')
                Read();
        }
        else if (Peek() == '\n')
        {
            Read();
        }

        return true;
    }

    // Emits the CodeBlock container token for the fence. The metadata carries the section
    // reader (wrapped to strip blockquote markers when inside a quote), the shared capture
    // builder, the shared lookahead and the opening fence as stop delimiter; the fence
    // content is streamed when the client handler calls metadata.ParseInlinesAsync.
    private Task ParseCodeInlinesAsync(string language, string fence)
    {
        TextReader reader = _depth > 0
            ? new FilteredBlockquoteReader(Reader, _depth, Bob)
            : Reader;

        return language.Trim().ToLowerInvariant() switch
        {
            "csharp" or "cs" or "c#" => EmitCodeBlockAsync(new CSharpCodeBlockMetadata(language, reader, Bob, _lookaheadBuffer, fence)),
            "json" => EmitCodeBlockAsync(new JsonCodeBlockMetadata(language, reader, Bob, _lookaheadBuffer, fence)),
            "xml" or "xaml" or "svg" => EmitCodeBlockAsync(new XmlCodeBlockMetadata(language, reader, Bob, _lookaheadBuffer, fence)),
            "html" => EmitCodeBlockAsync(new HtmlCodeBlockMetadata(language, reader, Bob, _lookaheadBuffer, fence)),
            "yaml" => EmitCodeBlockAsync(new YamlCodeBlockMetadata(language, reader, Bob, _lookaheadBuffer, fence)),
            "sql" => EmitCodeBlockAsync(new SqlCodeBlockMetadata(language, reader, Bob, _lookaheadBuffer, fence)),
            "typescript" or "ts" or "javascript" or "js" => EmitCodeBlockAsync(new TypeScriptCodeBlockMetadata(language, reader, Bob, _lookaheadBuffer, fence)),
            "css" => EmitCodeBlockAsync(new CssCodeBlockMetadata(language, reader, Bob, _lookaheadBuffer, fence)),
            "toml" => EmitCodeBlockAsync(new TomlCodeBlockMetadata(language, reader, Bob, _lookaheadBuffer, fence)),
            "java" => EmitCodeBlockAsync(new JavaCodeBlockMetadata(language, reader, Bob, _lookaheadBuffer, fence)),
            "c" => EmitCodeBlockAsync(new CCodeBlockMetadata(language, reader, Bob, _lookaheadBuffer, fence)),
            "cpp" or "c++" => EmitCodeBlockAsync(new CppCodeBlockMetadata(language, reader, Bob, _lookaheadBuffer, fence)),
            "rust" or "rs" => EmitCodeBlockAsync(new RustCodeBlockMetadata(language, reader, Bob, _lookaheadBuffer, fence)),
            "kotlin" or "kt" => EmitCodeBlockAsync(new KotlinCodeBlockMetadata(language, reader, Bob, _lookaheadBuffer, fence)),
            "go" or "golang" => EmitCodeBlockAsync(new GoCodeBlockMetadata(language, reader, Bob, _lookaheadBuffer, fence)),
            "swift" => EmitCodeBlockAsync(new SwiftCodeBlockMetadata(language, reader, Bob, _lookaheadBuffer, fence)),
            "python" or "py" => EmitCodeBlockAsync(new PythonCodeBlockMetadata(language, reader, Bob, _lookaheadBuffer, fence)),
            _ => EmitCodeBlockAsync(new GenericCodeBlockMetadata(language, reader, Bob, _lookaheadBuffer, fence))
        };
    }

    /// <summary>
    /// Attempts to parse a custom container fence at the current (line-start) position. An
    /// opening line <c>::: name</c> emits a CustomContainer token whose metadata streams the
    /// container content as a full markdown sub-document, stopping at the closing <c>:::</c>
    /// line; a bare <c>:::</c> line closes the container this tokenizer opened, emitting no
    /// token of its own. A bare <c>:::</c> with no container open at this level is literal
    /// text (in container mode the closing-fence check at the line start has already ended
    /// this instance, so such a line never reaches the construct chain).
    /// </summary>
    private async Task<bool> TryParseCustomContainerAsync()
    {
        if (PeekAhead(0) != ':' || PeekAhead(1) != ':' || PeekAhead(2) != ':')
            return false;

        // A bare ':::' line (only spaces or tabs after the markers, up to the line ending)
        // never opens a container: it is the closing fence.
        if (IsContainerClosingFenceLine())
        {
            if (!_containerOpen)
            {
                // No container is open at this level, so the bare ':::' is stray literal
                // text and the line is left to the regular grammar.
                return false;
            }

            // The closing fence closes the container this tokenizer opened. It emits no
            // token of its own: the container's handler completes when the content
            // sub-document stops at this line, and this level consumes the fence line.
            await CloseParagraphAsync();
            _pendingSoftBreak = false;
            await EmitTextAsync();
            ConsumeContainerFence();
            _containerOpen = false;
            return true;
        }

        // Opening line: '::: name'. The container is a block construct and interrupts an
        // open paragraph, like an ATX heading or a code fence.
        await CloseParagraphAsync();
        _pendingSoftBreak = false;
        await EmitTextAsync();

        // Consume the opening markers and the spaces or tabs between them and the name.
        ConsumeContainerFence();

        // Read the container name up to the line ending.
        var containerName = new StringBuilder();
        while (Peek() != -1 && Peek() != '\r' && Peek() != '\n')
        {
            containerName.Append((char)Read());
        }

        string name = containerName.ToString().Trim();

        // Consume the opening fence's own line break before the content sub-document runs:
        // a container renders as a box that starts on a fresh line, so the trigger line's
        // ending must not appear inside the box (the code fence gives its opening fence line
        // the same treatment). The capture keeps the line break, so the faithful text is
        // unaffected.
        if (Peek() == '\r')
            Read();
        if (Peek() == '\n')
            Read();

        // Inside a blockquote the content reader strips this level's quote markers, so the
        // container's content lines are parsed without the '>' decoration and a prefixed
        // closing fence is recognized (the same wrap the fenced code blocks use). The
        // container content is streamed when the client handler calls
        // metadata.ParseInlinesAsync; the post-emit work (the return below) runs right
        // after the awaited emit.
        TextReader reader = _depth > 0
            ? new FilteredBlockquoteReader(Reader, _depth, Bob)
            : Reader;

        _containerOpen = true;
        await _onToken(new MarkdownToken(MarkdownTokenType.CustomContainer, name,
            new CustomContainerMetadata(name, reader, Bob, _lookaheadBuffer)));

        return true;
    }

    /// <summary>
    /// Non-consumingly reports whether the current line is a container closing fence: the
    /// <c>:::</c> markers followed only by spaces or tabs, up to the line ending or end of
    /// stream. Up to three columns of leading indentation are allowed (the same allowance
    /// as the line-start constructs); four or more columns make the line indented code.
    /// </summary>
    private bool IsContainerClosingFenceLine()
    {
        int pos = 0;
        int column = 0;
        while ((PeekAhead(pos) == ' ' || PeekAhead(pos) == '\t') && column < 4)
        {
            column += PeekAhead(pos) == '\t' ? 4 - (column % 4) : 1;
            pos++;
        }

        if (column >= 4)
        {
            return false;
        }

        if (PeekAhead(pos) != ':' || PeekAhead(pos + 1) != ':' || PeekAhead(pos + 2) != ':')
        {
            return false;
        }

        // Only spaces or tabs may follow the markers before the line ending (or end of
        // stream, reported as '\0' by PeekAhead).
        pos += 3;
        char after = PeekAhead(pos);
        while (after == ' ' || after == '\t')
        {
            pos++;
            after = PeekAhead(pos);
        }

        return after is '\r' or '\n' or '\0';
    }

    // Consumes the container fence markers (':::') and any spaces or tabs that follow them,
    // up to (not including) the line ending. The main loop owns the line ending.
    private void ConsumeContainerFence()
    {
        for (int i = 0; i < 3; i++)
        {
            Read();
        }

        while (Peek() == ' ' || Peek() == '\t')
        {
            Read();
        }
    }

    private async Task<bool> TryParseTableAsync()
    {
        if (Peek() != '|') return false;

        await EmitTextAsync();
        Read(); // Consume |

        if (Peek() == '|') //this is invalid
        {
            _buffer.Append('|'); //put that pipe back
            return false;
        }

        // The table rows are streamed when the client handler calls
        // metadata.ParseInlinesAsync; the post-emit work (the optional closing pipe
        // consumption) runs right after the awaited emit.
        await _onToken(new MarkdownToken(MarkdownTokenType.Table, string.Empty,
            new TableMetadata(Reader, Bob, _lookaheadBuffer)));

        if (Peek() == '|')
        {
            Read();
        }

        return true;
    }
}
