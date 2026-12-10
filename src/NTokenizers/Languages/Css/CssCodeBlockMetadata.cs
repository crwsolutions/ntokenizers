using NTokenizers.Core;

namespace NTokenizers.Css;

/// <summary>
/// Metadata for CSS code block tokens with syntax highlighting support.
/// </summary>
public sealed class CssCodeBlockMetadata(string language, TextReader reader, Queue<char> lookahead, string stopDelimiter) : CodeBlockMetadata<CssToken>(language, reader, lookahead, stopDelimiter)
{
    internal override BaseSubTokenizer<CssToken> CreateTokenizer() => CssTokenizer.Create();
}
