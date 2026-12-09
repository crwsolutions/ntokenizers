using System.Text;
using NTokenizers.Core;

namespace NTokenizers.Markdown.Metadata;

/// <summary>
/// Metadata for footnote definition tokens (<c>[^id]: content</c>). The definition is a
/// block construct: the token's Value is empty and carries no content; the definition
/// content is streamed as a full markdown token stream (paragraphs, lists, and nested
/// constructs) by a nested MarkdownTokenizer, driven through
/// <see cref="InlineMetadata{MarkdownToken}.ParseInlinesAsync"/>. The content reader
/// (<see cref="FootnoteContentReader"/>) stops at a blank line, the start of the next
/// definition line, or end of stream, and leaves those lines to the tokenizer that opened
/// the definition.
/// </summary>
/// <param name="id">The footnote identifier from the <c>[^id]:</c> marker.</param>
/// <param name="reader">The section reader the sub-tokenizer reads from.</param>
/// <param name="capture">The capture builder that records every character of the stream.</param>
/// <param name="lookahead">The lookahead queue the sub-tokenizer reads from.</param>
public sealed class FootnoteDefinitionMetadata(string id, TextReader reader, StringBuilder capture, Queue<char> lookahead)
    : InlineMetadata<MarkdownToken>(reader, capture, lookahead)
{
    /// <summary>
    /// Gets the footnote identifier from the <c>[^id]:</c> marker.
    /// </summary>
    public string Id { get; } = id;

    internal override Task RunInlinesAsync(Func<MarkdownToken, Task> onToken, CancellationToken ct) =>
        new MarkdownTokenizer(0, dropClosingNewline: true).ParseAsync(Reader, Capture, Lookahead, ct, onToken);
}