using System.Text;

namespace NTokenizers.Core;

/// <summary>
/// A <see cref="TextReader"/> proxy that records every character it reads from the
/// wrapped reader. Installed once at each public entry point, it replaces the capture
/// builder the tokenizer pipeline used to thread: readers downstream may strip,
/// discard or replay characters, but the record stays faithful to the raw input.
/// </summary>
internal sealed class ProxyReader : TextReader
{
    private readonly TextReader _inner;
    private readonly StringBuilder _captured = new();

    internal ProxyReader(TextReader inner) => _inner = inner;

    public override int Read()
    {
        int c = _inner.Read();
        if (c != -1)
        {
            _captured.Append((char)c);
        }
        return c;
    }

    public override int Peek() => _inner.Peek();

    /// <summary>Every character read from the wrapped reader so far, in order.</summary>
    internal string CapturedText => _captured.ToString();
}