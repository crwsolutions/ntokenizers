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

            if ((Peek() == ' ' || Peek() == '-' || Peek() == ':') && (PeekAhead(1) == '-' || PeekAhead(1) == ':')) //Alignments row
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

                    // Try inline constructs
                    if (await TryParseBoldOrItalicAsync()) continue;
                    if (await TryParseInlineCodeAsync()) continue;
                    if (await TryParseLinkAsync()) continue;
                    if (await TryParseImageAsync()) continue;
                    if (await TryParseEmojiAsync()) continue;
                    if (await TryParseSubscriptAsync()) continue;
                    if (await TryParseStrikethroughAsync()) continue;
                    if (await TryParseSuperscriptAsync()) continue;
                    if (await TryParseInsertedTextAsync()) continue;
                    if (await TryParseMarkedTextAsync()) continue;

                    // Regular character
                    _buffer.Append((char)Read());
                }
            }

            if (Peek() == '\r')
            {
                Read();
            }
            if (Peek() == '\n')
            {
                Read();
            }

        } while (QuotedTableLineFollows() && !ct.IsCancellationRequested); //Next line of the table

        await EmitTextAsync();
    }

    /// <summary>
    /// Reports whether the next source line continues the table and, when it does,
    /// consumes its blockquote marker chain. Inside a quote every continuation line
    /// starts with this level's marker chain (per marker: up to three columns of spaces
    /// or tabs, <c>&gt;</c>, an optional single space — the same grammar the tokenizer's
    /// decision table walks). The chain is quote decoration: it is consumed as such, so
    /// the row processing sees the line's content and every quoted row lands in this one
    /// table. The chain is found with a peek-only scan (the scanned characters stay in
    /// the shared lookahead buffer, so nothing is lost when the line does not continue
    /// the table) and is consumed only when the line carries the full chain and its
    /// content starts with <c>|</c>. Outside a quote the check is the plain <c>|</c> test.
    /// </summary>
    private bool QuotedTableLineFollows()
    {
        if (_blockquoteDepth == 0)
        {
            return Peek() == '|';
        }

        int chain = ScanQuoteChainLength();
        if (chain == 0 || PeekAhead(chain) != '|')
        {
            return false;
        }

        for (int i = 0; i < chain; i++)
        {
            Read();
        }

        return true;
    }

    /// <summary>
    /// Scans this level's blockquote marker chain at the current position without
    /// consuming it and returns its length in characters; 0 when the line does not
    /// carry the full chain (a partial chain belongs to the line itself).
    /// </summary>
    private int ScanQuoteChainLength()
    {
        int pos = 0;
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
                return 0;
            }

            pos++; // the '>'
            if (PeekAhead(pos) == ' ')
            {
                pos++; // the optional single space is part of the marker
            }
        }

        return pos;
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
