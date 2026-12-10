using NTokenizers.Core;

namespace NTokenizers.C;

/// <summary>
/// Metadata for C code block tokens with syntax highlighting support.
/// </summary>
public sealed class CCodeBlockMetadata(string language, TextReader reader, Queue<char> lookahead, string stopDelimiter) : CodeBlockMetadata<CToken>(language, reader, lookahead, stopDelimiter)
{
    internal override BaseSubTokenizer<CToken> CreateTokenizer() => CTokenizer.Create();
}
