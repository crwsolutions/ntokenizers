using System.Text;

namespace NTokenizers.Core;

/// <summary>
/// Abstract base class for tokenizers that provides common functionality for parsing text streams.
/// </summary>
/// <remarks>
/// Token emission is asynchronous end-to-end: the parse loop awaits the client handler
/// (<see cref="Func{TResult}"/>-style <c>onToken</c>) for every token it produces. The await
/// in <see cref="EmitAsync"/> is the producer/consumer boundary: the tokenizer paces itself
/// to the client, and ordering, completion and error propagation hold by construction.
/// </remarks>
/// <typeparam name="TToken">The type of token to be produced by the tokenizer.</typeparam>
public abstract class BaseTokenizer<TToken> where TToken : IToken
{
    /// <summary>
    /// Buffer for characters that have been read ahead
    /// </summary>
    internal protected Queue<char> _lookaheadBuffer = new();

    private TextReader _reader = default!;

    /// <summary>
    /// The text reader for the input stream.
    /// </summary>
    internal protected TextReader Reader => _reader;

    /// <summary>
    /// The function to await for each token found. The parse loop awaits this for every
    /// token, so the client may do arbitrary asynchronous work (I/O, rendering, running a
    /// sub-tokenizer) per token.
    /// </summary>
    internal protected Func<TToken, Task> _onToken = default!;

    /// <summary>
    /// The internal buffer for accumulating characters.
    /// </summary>
    internal protected readonly StringBuilder _buffer = new();

    /// <summary>
    /// Emits a token: awaits the client handler. This await is the
    /// producer/consumer boundary.
    /// </summary>
    /// <param name="token">The token to emit.</param>
    internal protected Task EmitAsync(TToken token) => _onToken(token);

    /// <summary>
    /// Parses the input stream and awaits the onToken handler for each token found.
    /// The consumed source is not recorded; the ParseAndReturnSourceAsync overload
    /// returns it when the caller needs it.
    /// </summary>
    /// <param name="stream">The input stream to parse.</param>
    /// <param name="onToken">The function to await for each token found.</param>
    public async Task ParseAsync(Stream stream, Func<TToken, Task> onToken) =>
        await ParseAsync(new StreamReader(stream), new Queue<char>(), onToken);

    /// <summary>
    /// Parses the input stream and awaits the onToken handler for each token found,
    /// recording every character read and returning the consumed input as a string.
    /// </summary>
    /// <param name="stream">The input stream to parse.</param>
    /// <param name="onToken">The function to await for each token found.</param>
    /// <returns>The input stream as string</returns>
    public async Task<string> ParseAndReturnSourceAsync(Stream stream, Func<TToken, Task> onToken)
    {
        var proxy = new ProxyReader(new StreamReader(stream));
        await ParseAsync(proxy, new Queue<char>(), onToken);
        return proxy.CapturedText;
    }

    /// <summary>
    /// Parses the input stream and awaits the onToken handler for each token found.
    /// The consumed source is not recorded; the ParseAndReturnSourceAsync overload
    /// returns it when the caller needs it.
    /// </summary>
    /// <param name="stream">The input stream to parse.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <param name="onToken">The function to await for each token found.</param>
    public async Task ParseAsync(Stream stream, CancellationToken cancellationToken, Func<TToken, Task> onToken) =>
        await ParseAsync(new StreamReader(stream), new Queue<char>(), cancellationToken, onToken);

    /// <summary>
    /// Parses the input stream and awaits the onToken handler for each token found,
    /// recording every character read and returning the consumed input as a string.
    /// </summary>
    /// <param name="stream">The input stream to parse.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <param name="onToken">The function to await for each token found.</param>
    /// <returns>The input stream as string</returns>
    public async Task<string> ParseAndReturnSourceAsync(Stream stream, CancellationToken cancellationToken, Func<TToken, Task> onToken)
    {
        var proxy = new ProxyReader(new StreamReader(stream));
        await ParseAsync(proxy, new Queue<char>(), cancellationToken, onToken);
        return proxy.CapturedText;
    }

    /// <summary>
    /// Parses the input stream and awaits the onToken handler for each token found.
    /// The consumed source is not recorded; the ParseAndReturnSourceAsync overload
    /// returns it when the caller needs it.
    /// </summary>
    /// <param name="stream">The input stream to parse.</param>
    /// <param name="encoding">The encoding to use when reading the stream.</param>
    /// <param name="onToken">The function to await for each token found.</param>
    public async Task ParseAsync(Stream stream, Encoding encoding, Func<TToken, Task> onToken) =>
        await ParseAsync(new StreamReader(stream, encoding), new Queue<char>(), onToken);

    /// <summary>
    /// Parses the input stream and awaits the onToken handler for each token found,
    /// recording every character read and returning the consumed input as a string.
    /// </summary>
    /// <param name="stream">The input stream to parse.</param>
    /// <param name="encoding">The encoding to use when reading the stream.</param>
    /// <param name="onToken">The function to await for each token found.</param>
    /// <returns>The input stream as string</returns>
    public async Task<string> ParseAndReturnSourceAsync(Stream stream, Encoding encoding, Func<TToken, Task> onToken)
    {
        var proxy = new ProxyReader(new StreamReader(stream, encoding));
        await ParseAsync(proxy, new Queue<char>(), onToken);
        return proxy.CapturedText;
    }

    /// <summary>
    /// Parses the input stream and awaits the onToken handler for each token found.
    /// The consumed source is not recorded; the ParseAndReturnSourceAsync overload
    /// returns it when the caller needs it.
    /// </summary>
    /// <param name="stream">The input stream to parse.</param>
    /// <param name="encoding">The encoding to use when reading the stream.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <param name="onToken">The function to await for each token found.</param>
    public async Task ParseAsync(Stream stream, Encoding encoding, CancellationToken cancellationToken, Func<TToken, Task> onToken) =>
        await ParseAsync(new StreamReader(stream, encoding), new Queue<char>(), cancellationToken, onToken);

    /// <summary>
    /// Parses the input stream and awaits the onToken handler for each token found,
    /// recording every character read and returning the consumed input as a string.
    /// </summary>
    /// <param name="stream">The input stream to parse.</param>
    /// <param name="encoding">The encoding to use when reading the stream.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <param name="onToken">The function to await for each token found.</param>
    /// <returns>The input stream as string</returns>
    public async Task<string> ParseAndReturnSourceAsync(Stream stream, Encoding encoding, CancellationToken cancellationToken, Func<TToken, Task> onToken)
    {
        var proxy = new ProxyReader(new StreamReader(stream, encoding));
        await ParseAsync(proxy, new Queue<char>(), cancellationToken, onToken);
        return proxy.CapturedText;
    }

    /// <summary>
    /// Parses the input stream synchronously and awaits the onToken handler for each token found.
    /// The consumed source is not recorded; the ParseAndReturnSource overload returns it
    /// when the caller needs it. In-memory convenience: safe because the input is a memory
    /// stream and every await completes synchronously (no real IO, so no deadlock).
    /// </summary>
    /// <param name="stream">The input stream to parse.</param>
    /// <param name="onToken">The function to await for each token found.</param>
    public void Parse(Stream stream, Func<TToken, Task> onToken) =>
        ParseAsync(stream, onToken).GetAwaiter().GetResult();

    /// <summary>
    /// Parses the input stream synchronously and awaits the onToken handler for each token
    /// found, recording every character read and returning the consumed input as a string.
    /// In-memory convenience: safe because the input is a memory stream and every await
    /// completes synchronously (no real IO, so no deadlock).
    /// </summary>
    /// <param name="stream">The input stream to parse.</param>
    /// <param name="onToken">The function to await for each token found.</param>
    /// <returns>The input stream as string</returns>
    public string ParseAndReturnSource(Stream stream, Func<TToken, Task> onToken) =>
        ParseAndReturnSourceAsync(stream, onToken).GetAwaiter().GetResult();

    /// <summary>
    /// Parses the input stream synchronously and awaits the onToken handler for each token found.
    /// The consumed source is not recorded; the ParseAndReturnSource overload returns it
    /// when the caller needs it. In-memory convenience: safe because the input is a memory
    /// stream and every await completes synchronously (no real IO, so no deadlock).
    /// </summary>
    /// <param name="stream">The input stream to parse.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <param name="onToken">The function to await for each token found.</param>
    public void Parse(Stream stream, CancellationToken cancellationToken, Func<TToken, Task> onToken) =>
        ParseAsync(stream, cancellationToken, onToken).GetAwaiter().GetResult();

    /// <summary>
    /// Parses the input stream synchronously and awaits the onToken handler for each token
    /// found, recording every character read and returning the consumed input as a string.
    /// In-memory convenience: safe because the input is a memory stream and every await
    /// completes synchronously (no real IO, so no deadlock).
    /// </summary>
    /// <param name="stream">The input stream to parse.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <param name="onToken">The function to await for each token found.</param>
    /// <returns>The input stream as string</returns>
    public string ParseAndReturnSource(Stream stream, CancellationToken cancellationToken, Func<TToken, Task> onToken) =>
        ParseAndReturnSourceAsync(stream, cancellationToken, onToken).GetAwaiter().GetResult();

    /// <summary>
    /// Parses the input stream synchronously and awaits the onToken handler for each token found.
    /// The consumed source is not recorded; the ParseAndReturnSource overload returns it
    /// when the caller needs it. In-memory convenience: safe because the input is a memory
    /// stream and every await completes synchronously (no real IO, so no deadlock).
    /// </summary>
    /// <param name="stream">The input stream to parse.</param>
    /// <param name="encoding">The encoding to use when reading the stream.</param>
    /// <param name="onToken">The function to await for each token found.</param>
    public void Parse(Stream stream, Encoding encoding, Func<TToken, Task> onToken) =>
        ParseAsync(stream, encoding, onToken).GetAwaiter().GetResult();

    /// <summary>
    /// Parses the input stream synchronously and awaits the onToken handler for each token
    /// found, recording every character read and returning the consumed input as a string.
    /// In-memory convenience: safe because the input is a memory stream and every await
    /// completes synchronously (no real IO, so no deadlock).
    /// </summary>
    /// <param name="stream">The input stream to parse.</param>
    /// <param name="encoding">The encoding to use when reading the stream.</param>
    /// <param name="onToken">The function to await for each token found.</param>
    /// <returns>The input stream as string</returns>
    public string ParseAndReturnSource(Stream stream, Encoding encoding, Func<TToken, Task> onToken) =>
        ParseAndReturnSourceAsync(stream, encoding, onToken).GetAwaiter().GetResult();

    /// <summary>
    /// Parses the input stream synchronously and awaits the onToken handler for each token found.
    /// The consumed source is not recorded; the ParseAndReturnSource overload returns it
    /// when the caller needs it. In-memory convenience: safe because the input is a memory
    /// stream and every await completes synchronously (no real IO, so no deadlock).
    /// </summary>
    /// <param name="stream">The input stream to parse.</param>
    /// <param name="encoding">The encoding to use when reading the stream.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <param name="onToken">The function to await for each token found.</param>
    public void Parse(Stream stream, Encoding encoding, CancellationToken cancellationToken, Func<TToken, Task> onToken) =>
        ParseAsync(stream, encoding, cancellationToken, onToken).GetAwaiter().GetResult();

    /// <summary>
    /// Parses the input stream synchronously and awaits the onToken handler for each token
    /// found, recording every character read and returning the consumed input as a string.
    /// In-memory convenience: safe because the input is a memory stream and every await
    /// completes synchronously (no real IO, so no deadlock).
    /// </summary>
    /// <param name="stream">The input stream to parse.</param>
    /// <param name="encoding">The encoding to use when reading the stream.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <param name="onToken">The function to await for each token found.</param>
    /// <returns>The input stream as string</returns>
    public string ParseAndReturnSource(Stream stream, Encoding encoding, CancellationToken cancellationToken, Func<TToken, Task> onToken) =>
        ParseAndReturnSourceAsync(stream, encoding, cancellationToken, onToken).GetAwaiter().GetResult();

    /// <summary>
    /// Parses the input string and returns a list of tokens found.
    /// In-memory convenience: safe because the input is a memory stream and every await
    /// completes synchronously (no real IO, so no deadlock).
    /// </summary>
    /// <param name="input">The input string to parse.</param>
    /// <returns>A list of tokens found in the input string.</returns>
    public List<TToken> Parse(string input)
    {
        var tokens = new List<TToken>();
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(input));
        ParseAsync(stream, token =>
        {
            tokens.Add(token);
            return Task.CompletedTask;
        }).GetAwaiter().GetResult();
        return tokens;
    }

    /// <summary>
    /// Parses the input text reader and awaits the onToken handler for each token found.
    /// </summary>
    /// <param name="reader">The text reader to parse.</param>
    /// <param name="lookaheadBuffer">Look ahead buffer</param>
    /// <param name="onToken">The function to await for each token found.</param>
    internal async Task ParseAsync(TextReader reader, Queue<char> lookaheadBuffer, Func<TToken, Task> onToken)
    {
        _reader = reader;
        _onToken = onToken;
        _lookaheadBuffer = lookaheadBuffer;

        await ParseAsync(CancellationToken.None);
    }

    /// <summary>
    /// Parses the input text reader and awaits the onToken handler for each token found.
    /// </summary>
    /// <param name="reader">The text reader to parse.</param>
    /// <param name="lookaheadBuffer">Look ahead buffer</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <param name="onToken">The function to await for each token found.</param>
    internal async Task ParseAsync(TextReader reader, Queue<char> lookaheadBuffer, CancellationToken cancellationToken, Func<TToken, Task> onToken)
    {
        _reader = reader;
        _onToken = onToken;
        _lookaheadBuffer = lookaheadBuffer;

        await ParseAsync(cancellationToken);
    }

    /// <summary>
    /// Performs the actual parsing logic. This method must be implemented by derived classes.
    /// </summary>
    /// <param name="ct">A token to monitor for cancellation requests.</param>
    internal protected abstract Task ParseAsync(CancellationToken ct);

    internal int Peek()
    {
        if (_lookaheadBuffer.Count > 0)
            return _lookaheadBuffer.Peek();

        try
        {
            return _reader.Peek();
        }
        catch
        {
            return -1;
        }
    }

    internal virtual int Read()
    {
        if (_lookaheadBuffer.Count > 0)
            return _lookaheadBuffer.Dequeue();

        try
        {
            return _reader.Read();
        }
        catch
        {
            return -1;
        }
    }

    internal char PeekAhead(int offset)
    {
        while (_lookaheadBuffer.Count <= offset)
        {
            try
            {
                int next = _reader.Read();
                if (next == -1) return '\0';
                _lookaheadBuffer.Enqueue((char)next);
            }
            catch
            {
                return '\0'; // Stream is closed or has other I/O issues, return null character
            }
        }
        return _lookaheadBuffer.ElementAt(offset);
    }
}
