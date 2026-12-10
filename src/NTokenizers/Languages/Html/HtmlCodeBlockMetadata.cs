using NTokenizers.Core;

namespace NTokenizers.Html;

/// <summary>
/// Metadata for HTML code block tokens with syntax highlighting support.
/// </summary>
public sealed class HtmlCodeBlockMetadata(string language, TextReader reader, Queue<char> lookahead, string stopDelimiter) : CodeBlockMetadata<HtmlToken>(language, reader, lookahead, stopDelimiter)
{
    internal override BaseSubTokenizer<HtmlToken> CreateTokenizer() => HtmlTokenizer.Create();
}
