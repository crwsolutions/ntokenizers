using System.Text;

namespace NTokenizers.Markdown;

/// <summary>
/// Strips a list item's content indentation and returns sibling list markers to the parent
/// tokenizer without consuming them as item content. Inside a blockquote it first strips
/// the quote's marker chain at each line start (see <see cref="SkipBlockquotePrefix"/>),
/// so the item's continuation lines are classified on their content, the way the
/// decision table classifies them at the quote level.
/// </summary>
internal sealed class ListContentReader : TextReader
{
    private readonly TextReader _inner;
    private readonly int _contentOffset;
    private readonly StringBuilder _faithful;
    private readonly int _blockquoteDepth;
    private readonly Queue<ReadyCharacter> _ready = new();
    private readonly List<char> _handoff = new();
    private readonly Queue<char> _sourceReplay = new();
    private bool _lineStart;
    private bool _afterCarriageReturn;
    private bool _scopeEnded;

    internal ListContentReader(TextReader inner, int contentOffset, StringBuilder faithful, bool startsAtLineStart = false, int blockquoteDepth = 0)
    {
        _inner = inner;
        _contentOffset = contentOffset;
        _faithful = faithful;
        _blockquoteDepth = blockquoteDepth;
        _lineStart = startsAtLineStart;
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

        int value = _inner.Read();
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
            while (_ready.Peek().IsStripped)
            {
                _faithful.Append(_ready.Dequeue().Value);
            }

            return _ready.Count > 0 ? _ready.Peek().Value : (_scopeEnded ? -1 : _inner.Peek());
        }

        return _scopeEnded ? -1 : _inner.Peek();
    }

    /// <summary>
    /// Returns scope-ending blank lines and the sibling marker to the parent tokenizer's
    /// lookahead buffer after the item sub-document has completed.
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
    }

    private int ReadReady()
    {
        while (_ready.Peek().IsStripped)
        {
            _faithful.Append(_ready.Dequeue().Value);
        }

        int value = _ready.Dequeue().Value;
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

    private void PrepareLine()
    {
        if (_afterCarriageReturn)
        {
            _afterCarriageReturn = false;
            if (_inner.Peek() == '\n')
            {
                _ready.Enqueue(new ReadyCharacter((char)_inner.Read(), isStripped: false));
                return;
            }
        }

        var blankLines = new List<LinePrefix>();
        LinePrefix line;
        do
        {
            line = ReadLinePrefix();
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

        if (line.IsListMarker && line.IndentColumns < _contentOffset && line.IndentColumns < 4)
        {
            ScopeEnd(blankLines, line);
            return;
        }

        if (line.IsListMarker && line.IndentColumns >= 4 && line.IndentColumns < _contentOffset)
        {
            AppendFaithful(line.Prefix);
            foreach (char c in line.Characters)
            {
                _ready.Enqueue(new ReadyCharacter(c, isStripped: false));
            }
            _lineStart = false;
            return;
        }

        if (line.IsListMarker && line.IndentColumns < _contentOffset)
        {
            ScopeEnd(blankLines, line);
            return;
        }

        if (line.IsLineStartConstruct && line.IndentColumns < _contentOffset
            && IsThematicBreak(line.Characters, line.ContentStartIndex))
        {
            foreach (var blankLine in blankLines)
            {
                _handoff.AddRange(blankLine.Prefix);
                _handoff.AddRange(blankLine.Characters);
            }
            foreach (char c in line.Prefix)
            {
                _sourceReplay.Enqueue(c);
            }
            foreach (char c in line.Characters)
            {
                _sourceReplay.Enqueue(c);
            }
            _scopeEnded = true;
            return;
        }

        if (blankLines.Count > 0 && line.IndentColumns < _contentOffset)
        {
            ScopeEnd(blankLines, line);
            return;
        }

        foreach (var blankLine in blankLines)
        {
            QueueStrippedLine(blankLine);
        }

        QueueStrippedLine(line);
        _lineStart = false;
    }

    /// <summary>
    /// Strips the blockquote marker chain at the start of the current line when the item
    /// runs inside a blockquote (<see cref="_blockquoteDepth"/> markers, each: up to three
    /// columns of spaces or tabs, then <c>&gt;</c>, then an optional single space — the
    /// same grammar the tokenizer's decision table walks). The chain is committed as the
    /// line's prefix only when the line carries the full chain; with fewer markers
    /// <paramref name="complete"/> is false and the scanned characters belong to the line
    /// itself (its leading indentation or content, the lazy-continuation case).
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
            int at = _inner.Peek();
            while (column < 4 && (at == ' ' || at == '\t'))
            {
                mark.Add((char)_inner.Read());
                column += at == '\t' ? 4 - (column % 4) : 1;
                at = _inner.Peek();
            }

            if (column >= 4 || at != '>')
            {
                break;
            }

            mark.Add((char)_inner.Read()); // the '>'
            if (_inner.Peek() == ' ')
            {
                mark.Add((char)_inner.Read()); // the optional single space is part of the marker
            }

            scanned.AddRange(mark);
            stripped++;
        }

        complete = stripped == _blockquoteDepth;
        return scanned;
    }

    private LinePrefix ReadLinePrefix()
    {
        var scanned = SkipBlockquotePrefix(out bool complete);
        var prefix = new List<char>();
        var characters = new List<char>();
        if (complete)
        {
            prefix.AddRange(scanned);
        }
        else
        {
            // Incomplete chain: the scanned characters lead the line itself.
            characters.AddRange(scanned);
        }
        int columns = 0;

        while (true)
        {
            int next = _inner.Peek();
            if (next == ' ' || next == '\t')
            {
                char whitespace = (char)_inner.Read();
                characters.Add(whitespace);
                columns += whitespace == '\t' ? 4 - (columns % 4) : 1;
                continue;
            }

            if (next == '\r' || next == '\n' || next == -1)
            {
                if (next == '\r')
                {
                    characters.Add((char)_inner.Read());
                    if (_inner.Peek() == '\n')
                    {
                        characters.Add((char)_inner.Read());
                    }
                }
                else if (next == '\n')
                {
                    characters.Add((char)_inner.Read());
                }

                return new LinePrefix(characters, columns, isBlank: true, isListMarker: false, isLineStartConstruct: false, isEof: next == -1, prefix: prefix);
            }

            int contentStartIndex = characters.Count;
            char first = (char)_inner.Read();
            characters.Add(first);
            if (first is '-' or '*')
            {
                int nextCharacter = _inner.Peek();
                if (nextCharacter == first)
                {
                    while (_inner.Peek() == first)
                    {
                        characters.Add((char)_inner.Read());
                    }
                    if (_inner.Peek() == '\r')
                    {
                        characters.Add((char)_inner.Read());
                        if (_inner.Peek() == '\n')
                            characters.Add((char)_inner.Read());
                    }
                    else if (_inner.Peek() == '\n')
                    {
                        characters.Add((char)_inner.Read());
                    }
                    return new LinePrefix(characters, columns, isBlank: false, isListMarker: false, isLineStartConstruct: true, isEof: false, contentStartIndex, prefix: prefix);
                }
            }
            bool isListMarker = CaptureListMarkerSuffix(characters, characters[characters.Count - 1]);
            bool isLineStartConstruct = first is '#' or '>' or '`' or '~' or '|' or '-' or '*';
            return new LinePrefix(characters, columns, isBlank: false, isListMarker, isLineStartConstruct, isEof: false, contentStartIndex, prefix: prefix);
        }
    }

    private bool CaptureListMarkerSuffix(List<char> characters, char first)
    {
        if (first is '+' or '-' or '*')
        {
            int afterMarker = _inner.Peek();
            if (afterMarker == ' ')
            {
                characters.Add((char)_inner.Read());
                return true;
            }
            return afterMarker is '\r' or '\n' or -1;
        }

        if (!char.IsDigit(first))
        {
            return false;
        }

        int digits = 1;
        while (digits < 9 && char.IsDigit((char)_inner.Peek()))
        {
            characters.Add((char)_inner.Read());
            digits++;
        }

        int delimiter = _inner.Peek();
        if (delimiter is not ('.' or ')'))
        {
            return false;
        }

        characters.Add((char)_inner.Read());
        int afterDelimiter = _inner.Peek();
        if (afterDelimiter == ' ')
        {
            characters.Add((char)_inner.Read());
            return true;
        }

        return afterDelimiter is '\r' or '\n' or -1;
    }

    private static bool IsThematicBreak(List<char> characters, int start)
    {
        if (start >= characters.Count || characters[start] is not ('-' or '*' or '_'))
        {
            return false;
        }

        char marker = characters[start];
        int count = 0;
        for (int i = start; i < characters.Count; i++)
        {
            if (characters[i] != marker)
            {
                return false;
            }
            count++;
        }

        return count >= 3;
    }

    // Ends the item's scope. The blank lines and the sibling line are handed back to the
    // parent tokenizer as their ORIGINAL source lines (quote prefix included), so the
    // parent's decision table strips the prefix as usual; Handoff records them in the
    // faithful text.
    private void ScopeEnd(List<LinePrefix> blankLines, LinePrefix? siblingLine)
    {
        foreach (var blankLine in blankLines)
        {
            _handoff.AddRange(blankLine.Prefix);
            _handoff.AddRange(blankLine.Characters);
        }

        if (siblingLine != null)
        {
            _handoff.AddRange(siblingLine.Prefix);
            _handoff.AddRange(siblingLine.Characters);
        }

        _scopeEnded = true;
    }

    // Queues a content line for the item's sub-document: the stripped quote prefix is
    // quote decoration recorded in the faithful text (the line is not handed back), and
    // the remaining characters go through the content-offset strip.
    private void QueueStrippedLine(LinePrefix line)
    {
        AppendFaithful(line.Prefix);
        QueueStrippedLine(line.Characters);
    }

    private void AppendFaithful(List<char> characters)
    {
        foreach (char c in characters)
        {
            _faithful.Append(c);
        }
    }

    private void QueueStrippedLine(List<char> characters)
    {
        int columns = 0;
        foreach (char c in characters)
        {
            if (c is not (' ' or '\t'))
            {
                _ready.Enqueue(new ReadyCharacter(c, isStripped: false));
                continue;
            }

            int nextColumn = columns + (c == '\t' ? 4 - (columns % 4) : 1);
            if (columns >= _contentOffset)
            {
                if (c == '\t')
                {
                    for (int space = 0; space < nextColumn - columns; space++)
                    {
                        _ready.Enqueue(new ReadyCharacter(' ', isStripped: false));
                    }
                }
                else
                {
                    _ready.Enqueue(new ReadyCharacter(c, isStripped: false));
                }
            }
            else
            {
                _ready.Enqueue(new ReadyCharacter(c, isStripped: true));
                if (nextColumn > _contentOffset)
                {
                    for (int remainder = _contentOffset; remainder < nextColumn; remainder++)
                    {
                        _ready.Enqueue(new ReadyCharacter(' ', isStripped: false));
                    }
                }
            }
            columns = nextColumn;
        }

    }

    private sealed class LinePrefix
    {
        internal List<char> Characters { get; }
        internal int IndentColumns { get; }
        internal bool IsBlank { get; }
        internal bool IsListMarker { get; }
        internal bool IsLineStartConstruct { get; }
        internal bool IsEof { get; }
        internal int ContentStartIndex { get; }

        // The stripped blockquote marker chain at the line start (empty outside quotes or
        // when the line carries fewer markers than the level requires).
        internal List<char> Prefix { get; }

        internal LinePrefix(List<char> characters, int indentColumns, bool isBlank, bool isListMarker, bool isLineStartConstruct, bool isEof, int contentStartIndex = 0, List<char>? prefix = null)
        {
            Characters = characters;
            IndentColumns = indentColumns;
            IsBlank = isBlank;
            IsListMarker = isListMarker;
            IsLineStartConstruct = isLineStartConstruct;
            IsEof = isEof;
            ContentStartIndex = contentStartIndex;
            Prefix = prefix ?? new List<char>();
        }
    }

    private sealed class ReadyCharacter
    {
        internal char Value { get; }
        internal bool IsStripped { get; }

        internal ReadyCharacter(char value, bool isStripped)
        {
            Value = value;
            IsStripped = isStripped;
        }
    }
}
