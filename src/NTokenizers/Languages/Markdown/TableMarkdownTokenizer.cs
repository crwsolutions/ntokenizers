using NTokenizers.Markdown.Metadata;

namespace NTokenizers.Markdown;

internal class TableMarkdownTokenizer : BaseMarkdownTokenizer
{
    private readonly TableMetadata _tableMetaData;
    private readonly int _blockquoteDepth;

    internal TableMarkdownTokenizer(TableMetadata metadata)
    {
        _tableMetaData = metadata;
        _blockquoteDepth = metadata.BlockquoteDepth;
    }

    internal protected override async Task ParseAsync(CancellationToken ct)
    {
        do
        {
            if (ct.IsCancellationRequested) break;

            if (Peek() == '|')
            {
                Read();
            }

            if (IsAlignmentRow()) //Alignments row
            {
                var alignments = new List<Justify>();
                while (Peek() != -1 && Peek() != '\n' && Peek() != '\r')
                {
                    alignments.Add(ReadAlignment());
                    if (Peek() == '|')
                    {
                        Read();
                    }
                }
                _tableMetaData.Alignments = alignments;
                await _onToken(new MarkdownToken(MarkdownTokenType.TableAlignments, string.Empty));
            }
            else
            {
                await _onToken(new MarkdownToken(MarkdownTokenType.TableRow, string.Empty));
                await _onToken(new MarkdownToken(MarkdownTokenType.TableCell, string.Empty));

                while (Peek() != -1 && Peek() != '\n' && Peek() != '\r')
                {
                    if (Peek() == '|')
                    {
                        await EmitTextAsync();

                        Read();
                        if (Peek() != -1 && Peek() != '\n' && Peek() != '\r')
                        {
                            await _onToken(new MarkdownToken(MarkdownTokenType.TableCell, string.Empty));
                        }
                        else
                        {
                            break;
                        }
                    }

                    // The cell runs the same inline dispatch as every other container, so a
                    // construct that works in a paragraph works here. A construct that does not
                    // match consumes nothing, which is what keeps the cell delimiters and the
                    // row grid intact.
                    if (await TryParseInlineConstructAsync((char)Peek())) continue;

                    // Regular character
                    _buffer.Append((char)Read());
                }
            }

        } while (TryContinueTable() && !ct.IsCancellationRequested); //Next line of the table

        await EmitTextAsync();
    }

    /// <summary>
    /// Consumes this row's line ending and reports whether the table continues on the next
    /// line. The line ending <em>between</em> two rows is table structure - the row grid owns
    /// it and it stays out of the stream (contract R5/D2b). The table's <em>last</em> line
    /// ending is block separation: when no row follows, it is left untouched in the stream
    /// for the tokenizer that owns the line, which emits it (contract R2).
    ///
    /// Inside a quote every continuation line starts with this level's marker chain (per
    /// marker: up to three columns of spaces or tabs, <c>&gt;</c>, an optional single space -
    /// the same grammar the tokenizer's decision table walks). The chain is quote decoration:
    /// it is consumed as such, so the row processing sees the line's content and every quoted
    /// row lands in this one table. The chain is found with a peek-only scan (the scanned
    /// characters stay in the shared lookahead buffer, so nothing is lost when the line does
    /// not continue the table) and is consumed only when the line carries the full chain and
    /// its content starts with <c>|</c>. Outside a quote the check is the plain <c>|</c> test.
    /// </summary>
    private bool TryContinueTable()
    {
        // The next line starts past this row's line ending.
        int lineStart = Peek() == '\r' ? 1 : 0;
        if (PeekAhead(lineStart) == '\n')
        {
            lineStart++;
        }

        int chainEnd = lineStart;
        if (_blockquoteDepth > 0)
        {
            chainEnd = ScanQuoteChainEnd(lineStart);
            if (chainEnd == lineStart)
            {
                return false;
            }
        }

        if (PeekAhead(chainEnd) != '|')
        {
            return false;
        }

        // Another row follows: the line ending is row structure, so consume it - and the
        // continuation line's quote chain - and let the loop process that row.
        if (Peek() == '\r')
        {
            Read();
        }
        if (Peek() == '\n')
        {
            Read();
        }
        for (int i = 0; i < chainEnd - lineStart; i++)
        {
            Read();
        }

        return true;
    }

    /// <summary>
    /// Scans this level's blockquote marker chain starting at <paramref name="start"/> without
    /// consuming it and returns the position just past the chain, or <paramref name="start"/>
    /// itself when the line does not carry the full chain (a partial chain belongs to the line).
    /// </summary>
    private int ScanQuoteChainEnd(int start)
    {
        int pos = start;
        for (int marker = 0; marker < _blockquoteDepth; marker++)
        {
            int column = 0;
            while ((PeekAhead(pos) == ' ' || PeekAhead(pos) == '\t') && column < 4)
            {
                column += PeekAhead(pos) == '\t' ? 4 - (column % 4) : 1;
                pos++;
            }

            if (column >= 4 || PeekAhead(pos) != '>')
            {
                return start;
            }

            pos++; // the '>'
            if (PeekAhead(pos) == ' ')
            {
                pos++; // the optional single space is part of the marker
            }
        }

        return pos;
    }

    /// <summary>
    /// Reports whether the current line is the table's alignment row, decided on the line's
    /// whole content: it may hold only alignment characters - spaces, <c>:</c> and <c>-</c>,
    /// with <c>|</c> as the cell separator - and it must hold at least one <c>-</c>, because a
    /// cell of colons alone is not an alignment cell. Deciding on the first two characters
    /// instead read a data row whose first cell starts with a space plus <c>-</c> or <c>:</c>
    /// (<c>| - foo |</c>, <c>| :em: |</c>) as a second alignment row, and the row disappeared:
    /// no <see cref="MarkdownTokenType.TableRow"/>, no cells, no content in the stream.
    ///
    /// The scan peeks only. The characters stay in the shared lookahead buffer, so a line that
    /// is not the alignment row is processed as a data row from the position it was found at.
    /// </summary>
    private bool IsAlignmentRow()
    {
        bool hasDash = false;
        for (int pos = 0; ; pos++)
        {
            char c = PeekAhead(pos);
            if (c == '\0' || c == '\n' || c == '\r')
            {
                return hasDash;
            }

            if (c == '|' || c == ' ' || c == ':')
            {
                continue;
            }

            if (c != '-')
            {
                return false;
            }

            hasDash = true;
        }
    }

    private Justify ReadAlignment()
    {
        var justify = Justify.Left;

        while (Peek() == ' ')
        {
            Read();
        }

        if (Peek() == ':')
        {
            justify = Justify.Center;
            Read();
        }
        while (Peek() == '-' || Peek() == ' ')
        {
            Read();
        }
        if (Peek() == ':')
        {
            if (justify != Justify.Center)
            {
                justify = Justify.Right;
            }
            Read();
        }
        else
        {
            justify = Justify.Left;
            Read();
        }

        while (Peek() == ' ')
        {
            Read();
        }

        return justify;
    }
}
