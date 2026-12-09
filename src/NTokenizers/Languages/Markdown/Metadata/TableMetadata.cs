using System.Text;
using NTokenizers.Core;

namespace NTokenizers.Markdown.Metadata;

/// <summary>
/// Metadata for table tokens, containing column information.
/// </summary>
/// <param name="reader">The section reader the sub-tokenizer reads from.</param>
/// <param name="capture">The capture builder that records every character of the stream.</param>
/// <param name="lookahead">The lookahead queue the sub-tokenizer reads from.</param>
/// <param name="blockquoteDepth">The blockquote nesting depth the table was parsed at: 0
/// outside quotes, N inside N nested quotes. The sub-tokenizer strips this level's quote
/// marker chain from the continuation lines, so every quoted row lands in this one table
/// instead of splitting the table into one token per quoted line.</param>
public sealed class TableMetadata(TextReader reader, StringBuilder capture, Queue<char> lookahead, int blockquoteDepth = 0)
    : InlineMetadata<MarkdownToken>(reader, capture, lookahead)
{
    /// <summary>
    /// The blockquote nesting depth the table was parsed at: 0 outside quotes, N inside
    /// N nested quotes. Carried to the sub-tokenizer so it can strip this level's quote
    /// marker chain from the continuation lines.
    /// </summary>
    public int BlockquoteDepth { get; } = blockquoteDepth;

    /// <summary>
    /// List of text alignments for each column in the table.
    /// </summary>
    public List<Justify>? Alignments { get; internal set; }

    internal override Task RunInlinesAsync(Func<MarkdownToken, Task> onToken, CancellationToken ct) =>
        new TableMarkdownTokenizer(this).ParseAsync(Reader, Capture, Lookahead, ct, onToken);
}
