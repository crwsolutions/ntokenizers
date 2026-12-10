using NTokenizers.Core;

namespace NTokenizers.Sql;

/// <summary>
/// Metadata for SQL code block tokens with syntax highlighting support.
/// </summary>
public sealed class SqlCodeBlockMetadata(string language, TextReader reader, Queue<char> lookahead, string stopDelimiter) : CodeBlockMetadata<SqlToken>(language, reader, lookahead, stopDelimiter)
{
    internal override BaseSubTokenizer<SqlToken> CreateTokenizer() => SqlTokenizer.Create();
}
