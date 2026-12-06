using System.Text;
using NTokenizers.Core;

namespace NTokenizers.Markdown.Metadata;

/// <summary>
/// Metadata for custom container tokens. The container is a block construct: the opening
/// <c>::: name</c> line carries no state beyond its name, and the container content is
/// streamed as a full markdown token stream (paragraphs, block constructs, and nested
/// containers) by a nested MarkdownTokenizer in container mode, driven through
/// <see cref="InlineMetadata{MarkdownToken}.ParseInlinesAsync"/>. The nested tokenizer
/// stops at the container's closing fence line (a line that is exactly <c>:::</c> after
/// up to three columns of indentation) and leaves the line to the tokenizer that opened
/// the container, which consumes it; an unclosed container runs to end of stream.
/// </summary>
/// <param name="name">The container name from the opening <c>::: name</c> line (trimmed).</param>
/// <param name="reader">The section reader the sub-tokenizer reads from.</param>
/// <param name="capture">The capture builder that records every character of the stream.</param>
/// <param name="lookahead">The lookahead queue the sub-tokenizer reads from.</param>
public sealed class CustomContainerMetadata(string name, TextReader reader, StringBuilder capture, Queue<char> lookahead)
    : InlineMetadata<MarkdownToken>(reader, capture, lookahead)
{
    /// <summary>
    /// Gets the container name from the opening <c>::: name</c> line (trimmed).
    /// </summary>
    public string Name { get; } = name;

    internal override Task RunInlinesAsync(Func<MarkdownToken, Task> onToken, CancellationToken ct) =>
        new MarkdownTokenizer(0, dropClosingNewline: true, containerMode: true).ParseAsync(Reader, Capture, Lookahead, ct, onToken);
}