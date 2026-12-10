using NTokenizers.Core;

namespace NTokenizers.Typescript;

/// <summary>
/// Metadata for TypeScript code block tokens with syntax highlighting support.
/// </summary>
public sealed class TypeScriptCodeBlockMetadata(string language, TextReader reader, Queue<char> lookahead, string stopDelimiter) : CodeBlockMetadata<TypescriptToken>(language, reader, lookahead, stopDelimiter)
{
    internal override BaseSubTokenizer<TypescriptToken> CreateTokenizer() => TypescriptTokenizer.Create();
}
