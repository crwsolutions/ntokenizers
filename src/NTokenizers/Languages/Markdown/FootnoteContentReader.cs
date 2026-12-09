using System.Text;

namespace NTokenizers.Markdown;

/// <summary>
/// Strips a footnote definition's content indentation and returns the lines that end the
/// definition to the parent tokenizer without consuming them as definition content: a blank
/// line (any indentation) and the start of the next definition line (<c>[^id]:</c>). Inside
/// a blockquote it first strips the quote's marker chain at each line start (see
/// <see cref="SkipBlockquotePrefix"/>), so continuation lines are classified on their
/// content, the way the decision table classifies them at the quote level.
/// </summary>
/// <remarks>
/// The definition's content starts mid-line (on the definition's own line); that first line
/// is classified like any other, so a blank or definition-shaped start there ends the
/// definition as well. The content has no content offset: the sub-document begins mid-line,
/// so line starts are classified from the first character.
/// </remarks>
internal sealed class FootnoteContentReader : TextReader
{
    private readonly TextReader _inner;
    private readonly StringBuilder _faithful;
    private readonly int _blockquoteDepth;

    // Characters scanned for classification but not yet released: an ending line's
    // characters are handed back to the parent instead.
    private readonly Queue<char> _pushback = new();

    private readonly Queue<char> _ready = new();
    private readonly List<char> _handoff = new();
    private readonly Queue<char> _sourceReplay = new();
    private bool _lineStart;
    private bool _afterCarriageReturn;
    private bool _scopeEnded;

    internal FootnoteContentReader(TextReader inner, StringBuilder faithful, int blockquoteDepth = 0)
    {
        _inner = inner;
        _faithful = faithful;
        _blockquoteDepth = blockquoteDepth;
        _lineStart = true;
    }

    /// <inheritdoc/>
    public override int Read()
    {
        if (_ready.Count == 0 && _lineStart && !_scopeEnded)
        {
            PrepareLine();
        }

        if (_ready.Count > 0)
        {
            return ReadReady();
        }

        if (_scopeEnded)
        {
            return -1;
        }

        int value = ReadInner();
        UpdateLineState(value);
        return value;
    }

    /// <inheritdoc/>
    public override int Peek()
    {
        if (_ready.Count == 0 && _lineStart && !_scopeEnded)
        {
            PrepareLine();
        }

        if (_ready.Count > 0)
        {
            return _ready.Peek();
        }

        return _scopeEnded ? -1 : PeekInner(0);
    }

    /// <summary>
    /// Returns scope-ending blank lines, the next definition line and the characters
    /// scanned past them to the parent tokenizer's lookahead buffer after the content
    /// sub-document has completed.
    /// </summary>
    internal void Handoff(Queue<char> destination)
    {
        foreach (char c in _handoff)
        {
            _faithful.Append(c);
            destination.Enqueue(c);
        }
        _handoff.Clear();

        while (_sourceReplay.Count > 0)
        {
            destination.Enqueue(_sourceReplay.Dequeue());
        }

        // The classification scan peeks a character past the ending line into the pushback
        // buffer — in practice the line ending the parent owns (see StripLineEnding). These
        // characters follow the handoff and the replay in the source, so they are handed
        // back too: a line ending left here would be dropped, and the parent would lose
        // the break that closes an open paragraph before the next construct.
        while (_pushback.Count > 0)
        {
            char c = _pushback.Dequeue();
            _faithful.Append(c);
            destination.Enqueue(c);
        }
    }

    private int ReadReady()
    {
        int value = _ready.Dequeue();
        UpdateLineState(value);
        return value;
    }

    private void UpdateLineState(int value)
    {
        if (value == '\r')
        {
            _lineStart = true;
            _afterCarriageReturn = true;
        }
        else if (value == '\n')
        {
            _lineStart = true;
            _afterCarriageReturn = false;
        }
        else if (value != -1)
        {
            _lineStart = false;
            _afterCarriageReturn = false;
        }
    }

    // Reads from the underlying stream through the pushback buffer.
    private int ReadInner()
    {
        if (_pushback.Count > 0)
        {
            return _pushback.Dequeue();
        }
        return _inner.Read();
    }

    // Peeks up to a few characters ahead into the underlying stream through the pushback
    // buffer, so the definition-line scan can look past the first character without
    // consuming it.
    private int PeekInner(int offset)
    {
        while (_pushback.Count <= offset)
        {
            int next = _inner.Peek();
            if (next == -1)
            {
                return -1;
            }
            _pushback.Enqueue((char)_inner.Read());
        }
        return _pushback.ElementAt(offset);
    }

    private void PrepareLine()
    {
        if (_afterCarriageReturn)
        {
            _afterCarriageReturn = false;
            if (PeekInner(0) == '\n')
            {
                _ready.Enqueue((char)ReadInner());
                return;
            }
        }

        var blankLines = new List<LineInfo>();
        LineInfo line;
        do
        {
            line = ReadLineInfo();
            if (line.IsBlank)
            {
                blankLines.Add(line);
            }
        }
        while (line.IsBlank && !line.IsEof);

        if (line.IsEof)
        {
            ScopeEnd(blankLines, null);
            return;
        }

        // The definition's content has no content offset (the sub-document starts
        // mid-line), so a blank line of any indentation ends the definition, and so does
        // the start of the next definition line. A list marker of any indentation is
        // definition content (GFM footnotes allow list content; the marker is not indented
        // code here).
        if (blankLines.Count > 0 || line.IsDefinitionLine)
        {
            // The blank lines are handed back as their source lines; the next definition
            // line is REPLAYED from the source (line ending stripped) so the parent
            // tokenizer re-parses it as a line start, exactly as the list item reader
            // replays a scope-ending thematic break.
            var endingLine = line.IsDefinitionLine ? StripLineEnding(line.Characters) : line.Characters;
            ScopeEnd(blankLines, line, line.IsDefinitionLine ? endingLine : null);
            return;
        }

        QueueStrippedLine(line);
        _lineStart = false;
    }

    // Reads one line of the underlying stream into a LineInfo, consuming it. The quote
    // marker chain at the line start is stripped when the line carries the full chain
    // (inside a blockquote), exactly as ListContentReader does it.
    private LineInfo ReadLineInfo()
    {
        var prefix = new List<char>();
        var characters = new List<char>();

        var scanned = SkipBlockquotePrefix(out bool complete);
        if (complete)
        {
            prefix.AddRange(scanned);
        }
        else
        {
            // Incomplete chain: the scanned characters lead the line itself.
            characters.AddRange(scanned);
        }

        while (true)
        {
            int next = PeekInner(0);
            if (next == ' ' || next == '\t')
            {
                characters.Add((char)ReadInner());
                continue;
            }

            if (next == '\r' || next == '\n' || next == -1)
            {
                if (next == '\r')
                {
                    characters.Add((char)ReadInner());
                    if (PeekInner(0) == '\n')
                    {
                        characters.Add((char)ReadInner());
                    }
                }
                else if (next == '\n')
                {
                    characters.Add((char)ReadInner());
                }

                return new LineInfo(characters, isBlank: true, isDefinitionLine: false, isEof: next == -1, prefix: prefix);
            }

            // A definition line: "[^id]:" at the start of the line's characters (after the
            // stripped quote prefix). The classification is a pure lookahead; the rest of
            // the line is read below like any other content.
            bool isDefinitionLine = characters.Count == 0 && next == '[' && PeekInner(1) == '^';
            if (isDefinitionLine)
            {
                int scan = 2;
                while (BaseMarkdownTokenizer.IsFootnoteIdChar((char)PeekInner(scan))) scan++;
                isDefinitionLine = scan > 2 && PeekInner(scan) == ']' && PeekInner(scan + 1) == ':';
            }

            // Read the rest of the line up to (not including) the line ending or end of
            // stream.
            while (true)
            {
                int ch = PeekInner(0);
                if (ch == -1 || ch == '\r' || ch == '\n')
                {
                    break;
                }
                characters.Add((char)ReadInner());
            }

            // A list marker after the line's leading whitespace is definition content at
            // any indentation (the definition's content has no content offset, so a marker
            // line is never indented code): the marker's leading whitespace is decoration,
            // like a list item's content offset, and is recorded in the faithful text
            // instead of the token stream, so the sub-document sees the marker at its line
            // start and opens the list.
            int markerStart = 0;
            while (markerStart < characters.Count && (characters[markerStart] == ' ' || characters[markerStart] == '\t'))
            {
                markerStart++;
            }

            bool isListMarker = false;
            if (markerStart < characters.Count)
            {
                char ch = characters[markerStart];
                if (ch == '+' || ch == '-' || ch == '*')
                {
                    char after = markerStart + 1 < characters.Count ? characters[markerStart + 1] : '\n';
                    isListMarker = after == ' ' || after == '\t' || after == '\r' || after == '\n';
                }
                else if (ch >= '0' && ch <= '9')
                {
                    int scan = markerStart;
                    while (scan < characters.Count && characters[scan] >= '0' && characters[scan] <= '9') scan++;
                    char delimiter = scan < characters.Count ? characters[scan] : '\n';
                    char after = scan + 1 < characters.Count ? characters[scan + 1] : '\n';
                    isListMarker = (delimiter == '.' || delimiter == ')') && (after == ' ' || after == '\t' || after == '\r' || after == '\n');
                }
            }

            if (isListMarker)
            {
                // The marker's leading whitespace is decoration (like a list item's content
                // offset): it is recorded in the faithful text, and the sub-document sees the
                // marker at its line start.
                foreach (char c in characters.GetRange(0, markerStart))
                {
                    _faithful.Append(c);
                }
                characters = characters.GetRange(markerStart, characters.Count - markerStart);
            }

            return new LineInfo(characters, isBlank: false, isDefinitionLine: isDefinitionLine, isEof: false, prefix: prefix);
        }
    }

    /// <summary>
    /// Strips the blockquote marker chain at the start of the current line when the content
    /// runs inside a blockquote (<see cref="_blockquoteDepth"/> markers, each: up to three
    /// columns of spaces or tabs, then <c>&gt;</c>, then an optional single space — the same
    /// grammar the tokenizer's decision table walks). The chain is committed as the line's
    /// prefix only when the line carries the full chain; with fewer markers the scanned
    /// characters belong to the line itself.
    /// </summary>
    private List<char> SkipBlockquotePrefix(out bool complete)
    {
        var scanned = new List<char>();
        complete = true;
        if (_blockquoteDepth <= 0)
        {
            return scanned;
        }

        int stripped = 0;
        while (stripped < _blockquoteDepth)
        {
            var mark = new List<char>();
            int column = 0;
            int at = PeekInner(0);
            while (column < 4 && (at == ' ' || at == '\t'))
            {
                mark.Add((char)ReadInner());
                column += at == '\t' ? 4 - (column % 4) : 1;
                at = PeekInner(0);
            }

            if (column >= 4 || at != '>')
            {
                break;
            }

            mark.Add((char)ReadInner()); // the '>'
            if (PeekInner(0) == ' ')
            {
                mark.Add((char)ReadInner()); // the optional single space is part of the marker
            }

            scanned.AddRange(mark);
            stripped++;
        }

        complete = stripped == _blockquoteDepth;
        return scanned;
    }

    // Ends the definition's scope. The blank lines and the ending line are handed back to
    // the parent tokenizer as their ORIGINAL source lines (quote prefix included), so the
    // parent's own line-start grammar decides their fate; Handoff records them in the
    // faithful text.
    private void ScopeEnd(List<LineInfo> blankLines, LineInfo? endingLine, List<char>? replayCharacters = null)
    {
        foreach (var blankLine in blankLines)
        {
            _handoff.AddRange(blankLine.Prefix);
            _handoff.AddRange(blankLine.Characters);
        }

        if (endingLine != null)
        {
            if (replayCharacters != null)
            {
                // The ending line is replayed from the source: the parent re-parses it as a
                // line start. The stripped prefix stays faithful-text decoration.
                foreach (char c in endingLine.Prefix)
                {
                    _faithful.Append(c);
                }
                foreach (char c in replayCharacters)
                {
                    _faithful.Append(c);
                    _sourceReplay.Enqueue(c);
                }
            }
            else
            {
                _handoff.AddRange(endingLine.Prefix);
                _handoff.AddRange(endingLine.Characters);
            }
        }

        _scopeEnded = true;
    }

    // Returns the line's characters without the trailing line ending (the parent owns the
    // line ending: its main loop emits it as separator whitespace).
    private static List<char> StripLineEnding(List<char> characters)
    {
        int end = characters.Count;
        while (end > 0 && characters[end - 1] is '\r' or '\n') end--;
        return characters.GetRange(0, end);
    }

    // Queues a content line for the sub-document: the stripped quote prefix is quote
    // decoration recorded in the faithful text (the line is not handed back). The line's
    // characters go through unstripped: the definition's content has no content offset.
    private void QueueStrippedLine(LineInfo line)
    {
        foreach (char c in line.Prefix)
        {
            _faithful.Append(c);
        }
        foreach (char c in line.Characters)
        {
            _ready.Enqueue(c);
        }
    }

    private sealed class LineInfo
    {
        internal List<char> Characters { get; }
        internal bool IsBlank { get; }
        internal bool IsDefinitionLine { get; }
        internal bool IsEof { get; }

        // The stripped blockquote marker chain at the line start (empty outside quotes or
        // when the line carries fewer markers than the level requires).
        internal List<char> Prefix { get; }

        internal LineInfo(List<char> characters, bool isBlank, bool isDefinitionLine, bool isEof, List<char>? prefix = null)
        {
            Characters = characters;
            IsBlank = isBlank;
            IsDefinitionLine = isDefinitionLine;
            IsEof = isEof;
            Prefix = prefix ?? new List<char>();
        }
    }
}