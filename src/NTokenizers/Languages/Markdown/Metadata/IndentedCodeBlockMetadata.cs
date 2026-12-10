using NTokenizers.Core;

namespace NTokenizers.Markdown.Metadata;

/// <summary>
/// Metadata for indented code block tokens.
/// </summary>
/// <param name="reader">The section reader the sub-tokenizer reads from.</param>
/// <param name="lookahead">The lookahead queue the sub-tokenizer reads from.</param>
public sealed class IndentedCodeBlockMetadata(TextReader reader, Queue<char> lookahead)
    : InlineMetadata<MarkdownToken>(reader, lookahead)
{
    internal override Task RunInlinesAsync(Func<MarkdownToken, Task> onToken, CancellationToken ct) =>
        IndentedCodeBlockContentTokenizer.Create().ParseAsync(Reader, Lookahead, ct, onToken);
}
