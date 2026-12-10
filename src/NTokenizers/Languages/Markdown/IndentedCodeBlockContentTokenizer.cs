using System.Text;
using NTokenizers.Core;

namespace NTokenizers.Markdown;

/// <summary>
/// Parses the plain-text content of an indented code block, line by line. The content is
/// emitted as Text tokens using the same word rule as the main MarkdownTokenizer loop (a
/// word is emitted at every space that follows more than one buffered character, and line
/// breaks stay literal). No inline syntax is parsed: the content is code, not markdown.
/// The block ends at a non-indented line, at a blank line that no code line follows, or at
/// end of stream: those lines are left untouched in the stream for the tokenizer that owns
/// them. Only line starts (indentation plus first character) are ever looked ahead, so the
/// lookahead stays bounded.
/// </summary>
internal sealed class IndentedCodeBlockContentTokenizer : BaseMarkdownTokenizer
{
    internal static IndentedCodeBlockContentTokenizer Create() => new();

    // Line-start tracking for the word emission rule, per content line.
    private bool _atLineStart = true;

    // Blank lines inside the open indented code block that are not yet known to belong to
    // the block. Each buffered blank line contributes its (indentation-removed) content plus
    // "\n". They are flushed when a code content line follows, and dropped when the block
    // ends first.
    private readonly StringBuilder _pendingBlankContent = new();

    internal protected override async Task ParseAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            // Classify the line at the current position without consuming it.
            LineStart kind = PeekCurrentLineKind(this);

            if (kind == LineStart.IndentedContent)
            {
                // Code content: flush the pending blank lines that precede it, then emit
                // this line (its first four columns removed). Its line ending stays inside
                // the content - except on the block's last line, whose ending is block
                // separation: it is left in the stream for the tokenizer that owns the line
                // (contract R5/D3a).
                bool lastLine = !BlockContinuesAfterLine(this, LineEndOffset(this));
                (string line, bool hasLineEnding) = ReadLineText(this, consumeLineEnding: !lastLine);
                await EmitTextAsync();
                _pendingBlankContent.Append(RemoveLeadingIndent(line));
                if (hasLineEnding && !lastLine)
                {
                    _pendingBlankContent.Append('\n');
                }
                await EmitContentAsync(_pendingBlankContent.ToString());
                _pendingBlankContent.Clear();
                if (lastLine)
                {
                    break; // The line ending is left for the owning tokenizer's main loop.
                }
                continue;
            }

            if (kind == LineStart.Blank)
            {
                // A blank line belongs to the block when code content follows it - after any
                // number of blank lines: a trailing blank run is not the block's content and
                // is left untouched, so the tokenizer that owns the line emits it
                // (contract R1/R2). A blank line that is part of the block is buffered with
                // the lines around it, its first four columns removed so an indented blank
                // line keeps any whitespace beyond those columns.
                if (PeekCurrentLineKind(this, EndOfBlankRun(this)) != LineStart.IndentedContent)
                {
                    break;
                }

                while (PeekCurrentLineKind(this) == LineStart.Blank)
                {
                    (string line, _) = ReadLineText(this);
                    await EmitTextAsync();
                    _pendingBlankContent.Append(RemoveLeadingIndent(line)).Append('\n');
                }
                continue;
            }

            // A non-indented, non-blank line ends the block. It is left untouched so the
            // tokenizer that owns it processes it as a normal line. End of stream also ends
            // the block.
            break;
        }

        await EmitTextAsync();
    }

    /// <summary>
    /// Emits the given (indentation-removed) content line as Text tokens, using the same
    /// word rule as the main MarkdownTokenizer loop: a word is emitted at every space that
    /// follows more than one buffered character (the emitted token includes the triggering
    /// space). Line breaks stay literal in the content; leading indentation of a line does
    /// not emit by itself.
    /// </summary>
    private async Task EmitContentAsync(string content)
    {
        _atLineStart = true; // start of a content line
        foreach (char c in content)
        {
            if (c != '\n' && _atLineStart && !char.IsWhiteSpace(c))
            {
                _atLineStart = false; // first content character of the line
            }

            _buffer.Append(c);

            if (c == '\n')
            {
                _atLineStart = true; // next line; line breaks stay literal
            }
            else if (!_atLineStart && c == ' ' && _buffer.Length > 1)
            {
                await EmitTextAsync(); // word rule of the main loop, applied after the append
            }
        }
    }

    /// <summary>
    /// What kind of line starts at the current position of the given tokenizer.
    /// </summary>
    internal enum LineStart
    {
        // End of stream.
        End,

        // A blank line (no characters, or only spaces/tabs).
        Blank,

        // A line with at least four columns of indentation followed by non-blank content.
        IndentedContent,

        // Any other line (e.g. a paragraph line, a heading, or a construct with up to three
        // columns of indentation).
        Other
    }

    /// <summary>
    /// Classifies the line at the current position of the given tokenizer, which must be a
    /// line start, optionally starting <paramref name="offset"/> characters ahead. Only the
    /// leading spaces/tabs and the first content character are examined, so the lookahead
    /// stays bounded. Nothing is consumed; the position is left where it was. Shared with
    /// the main tokenizer, which uses it for the block start detection before the content
    /// tokenizer is wired to the stream.
    /// </summary>
    internal static LineStart PeekCurrentLineKind(BaseTokenizer<MarkdownToken> tokenizer, int offset = 0)
    {
        int columns = 0;
        int pos = 0;
        while (true)
        {
            char c = tokenizer.PeekAhead(pos + offset);
            if (c != ' ' && c != '\t')
            {
                break;
            }
            // A tab counts as the number of spaces to the next 4-column tab stop.
            columns += c == '\t' ? 4 - (columns % 4) : 1;
            pos++;
        }

        char ch = tokenizer.PeekAhead(pos + offset);
        if (ch == '\0')
        {
            return LineStart.End;
        }
        if (ch == ' ' || ch == '\t' || ch == '\r' || ch == '\n')
        {
            return LineStart.Blank;
        }
        return columns >= 4 ? LineStart.IndentedContent : LineStart.Other;
    }

    /// <summary>
    /// Reads one line from the stream of the given tokenizer: the line content (with any
    /// trailing \r removed; an empty string at end of stream) and whether a line ending was
    /// present. The line ending is consumed as well, leaving the position at the start of
    /// the next line - unless <paramref name="consumeLineEnding"/> is false, which leaves
    /// the position at the line ending for the caller to hand it back. The caller decides
    /// whether to include the line ending in its output.
    /// </summary>
    internal static (string line, bool hasLineEnding) ReadLineText(BaseTokenizer<MarkdownToken> tokenizer, bool consumeLineEnding = true)
    {
        var line = new StringBuilder();
        while (true)
        {
            int c = tokenizer.Peek();
            if (c == -1 || c == '\n')
            {
                break;
            }
            line.Append((char)tokenizer.Read());
        }
        if (line.Length > 0 && line[line.Length - 1] == '\r')
        {
            line.Length--;
        }
        bool hasLineEnding = tokenizer.Peek() == '\n';
        if (hasLineEnding && consumeLineEnding)
        {
            tokenizer.Read();
        }
        return (line.Length > 0 ? line.ToString() : string.Empty, hasLineEnding);
    }

    /// <summary>
    /// The offset just past the line ending of the line that starts <paramref name="offset"/>
    /// characters ahead, or -1 when the stream ends within that line. Only the line's own
    /// characters are examined, so the lookahead stays bounded by the line.
    /// </summary>
    private static int LineEndOffset(BaseTokenizer<MarkdownToken> tokenizer, int offset = 0)
    {
        int pos = offset;
        while (true)
        {
            char c = tokenizer.PeekAhead(pos);
            if (c == '\0')
            {
                return -1;
            }
            if (c == '\n')
            {
                return pos + 1;
            }
            pos++;
        }
    }

    /// <summary>
    /// Whether the indented code block continues after the line that starts at
    /// <paramref name="offset"/>: code content on the very next line, or a blank run that
    /// code content follows.
    /// </summary>
    private static bool BlockContinuesAfterLine(BaseTokenizer<MarkdownToken> tokenizer, int offset)
    {
        if (offset < 0)
        {
            return false; // The line ends the stream: it is the block's last line.
        }

        LineStart next = PeekCurrentLineKind(tokenizer, offset);
        if (next == LineStart.IndentedContent)
        {
            return true;
        }
        if (next != LineStart.Blank)
        {
            return false;
        }

        return PeekCurrentLineKind(tokenizer, EndOfBlankRun(tokenizer, offset)) == LineStart.IndentedContent;
    }

    /// <summary>
    /// The offset of the first non-blank line at or after <paramref name="offset"/>: the end
    /// of the blank run that starts there. Only line starts are examined, so the lookahead
    /// stays bounded by the run itself.
    /// </summary>
    private static int EndOfBlankRun(BaseTokenizer<MarkdownToken> tokenizer, int offset = 0)
    {
        int pos = offset;
        while (PeekCurrentLineKind(tokenizer, pos) == LineStart.Blank)
        {
            int lineEnd = LineEndOffset(tokenizer, pos);
            if (lineEnd < 0)
            {
                return pos; // The blank line ends the stream: no line follows the run.
            }
            pos = lineEnd;
        }
        return pos;
    }

    /// <summary>
    /// Removes up to the first four columns of indentation (spaces or tabs) from the given
    /// line, preserving any additional indentation beyond the first four columns. A line with
    /// fewer than four columns of indentation is reduced to its remaining (non-whitespace)
    /// content, so an indented blank line never adds visible indentation to the code.
    /// </summary>
    internal static string RemoveLeadingIndent(string line)
    {
        int columns = 0;
        int i = 0;
        while (i < line.Length)
        {
            char ch = line[i];
            if (ch != ' ' && ch != '\t')
            {
                break;
            }
            // A tab counts as the number of spaces to the next 4-column tab stop.
            columns += ch == '\t' ? 4 - (columns % 4) : 1;
            i++;
            if (columns >= 4)
            {
                break;
            }
        }

        return i < line.Length ? line.Substring(i) : string.Empty;
    }
}
