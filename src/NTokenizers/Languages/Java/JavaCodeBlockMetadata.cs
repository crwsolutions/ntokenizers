using NTokenizers.Core;

namespace NTokenizers.Java;

/// <summary>
/// Metadata for Java code block tokens with syntax highlighting support.
/// </summary>
public sealed class JavaCodeBlockMetadata(string language, TextReader reader, Queue<char> lookahead, string stopDelimiter) : CodeBlockMetadata<JavaToken>(language, reader, lookahead, stopDelimiter)
{
    internal override BaseSubTokenizer<JavaToken> CreateTokenizer() => JavaTokenizer.Create();
}
