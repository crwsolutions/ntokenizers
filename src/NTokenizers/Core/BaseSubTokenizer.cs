using NTokenizers.Extensions;

namespace NTokenizers.Core;

/// <summary>
/// Abstract base class for sub-tokenizers that provides functionality for parsing text streams
/// with a stop delimiter.
/// </summary>
/// <typeparam name="TToken">The type of token to be produced by the sub-tokenizer.</typeparam>
public abstract class BaseSubTokenizer<TToken> : BaseTokenizer<TToken> where TToken : IToken
{
    private bool _stop = false;
    private string delimiter = string.Empty;
    private int delLength = 0;

    /// <summary>
    /// Parses the input text reader and awaits the onToken handler for each token found,
    /// stopping when the specified delimiter is encountered. The consumed source is not
    /// recorded; the ParseAndReturnSourceAsync overload returns it when the caller needs it.
    /// </summary>
    /// <param name="reader">The text reader to parse.</param>
    /// <param name="stopDelimiter">The delimiter that stops parsing, or null to parse until end of stream.</param>
    /// <param name="onToken">The function to await for each token found.</param>
    public async Task ParseAsync(TextReader reader, string? stopDelimiter, Func<TToken, Task> onToken)
    {
        SetDelimiter(stopDelimiter);
        await ParseAsync(reader, _lookaheadBuffer, onToken);
    }

    /// <summary>
    /// Parses the input text reader and awaits the onToken handler for each token found,
    /// stopping when the specified delimiter is encountered, recording every character read
    /// and returning the consumed input as a string.
    /// </summary>
    /// <param name="reader">The text reader to parse.</param>
    /// <param name="stopDelimiter">The delimiter that stops parsing, or null to parse until end of stream.</param>
    /// <param name="onToken">The function to await for each token found.</param>
    /// <returns>The consumed input as string</returns>
    public async Task<string> ParseAndReturnSourceAsync(TextReader reader, string? stopDelimiter, Func<TToken, Task> onToken)
    {
        var proxy = new ProxyReader(reader);
        SetDelimiter(stopDelimiter);
        await ParseAsync(proxy, _lookaheadBuffer, onToken);
        return proxy.CapturedText;
    }

    /// <summary>
    /// Parses the input text reader and awaits the onToken handler for each token found,
    /// stopping when the specified delimiter is encountered. The consumed source is not
    /// recorded; the ParseAndReturnSourceAsync overload returns it when the caller needs it.
    /// </summary>
    /// <param name="reader">The text reader to parse.</param>
    /// <param name="stopDelimiter">The delimiter that stops parsing, or null to parse until end of stream.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <param name="onToken">The function to await for each token found.</param>
    public async Task ParseAsync(TextReader reader, string? stopDelimiter, CancellationToken cancellationToken, Func<TToken, Task> onToken)
    {
        SetDelimiter(stopDelimiter);
        await ParseAsync(reader, _lookaheadBuffer, cancellationToken, onToken);
    }

    /// <summary>
    /// Parses the input text reader and awaits the onToken handler for each token found,
    /// stopping when the specified delimiter is encountered, recording every character read
    /// and returning the consumed input as a string.
    /// </summary>
    /// <param name="reader">The text reader to parse.</param>
    /// <param name="stopDelimiter">The delimiter that stops parsing, or null to parse until end of stream.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <param name="onToken">The function to await for each token found.</param>
    /// <returns>The consumed input as string</returns>
    public async Task<string> ParseAndReturnSourceAsync(TextReader reader, string? stopDelimiter, CancellationToken cancellationToken, Func<TToken, Task> onToken)
    {
        var proxy = new ProxyReader(reader);
        SetDelimiter(stopDelimiter);
        await ParseAsync(proxy, _lookaheadBuffer, cancellationToken, onToken);
        return proxy.CapturedText;
    }

    internal async Task ParseAsync(TextReader reader, Queue<char> lookaheadBuffer, string? stopDelimiter, CancellationToken ct, Func<TToken, Task> onToken)
    {
        SetDelimiter(stopDelimiter);
        await ParseAsync(reader, lookaheadBuffer, ct, onToken);
    }

    /// <summary>
    /// Asynchronously tokenizes characters from the input stream, processing each character using the provided async delegate.
    /// This method ensures sequential execution of the character processing tasks and handles cancellation through the provided token.
    /// </summary>
    /// <param name="ct">The cancellation token to monitor for cancellation requests.</param>
    /// <param name="processCharAsync">The asynchronous function to invoke for each character during tokenization.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    internal protected async Task TokenizeCharactersAsync(CancellationToken ct, Func<char, Task> processCharAsync)
    {
        if (delLength == 0)
        {
            // No delimiter, parse until end of stream
            while (!ct.IsCancellationRequested)
            {
                int ic = Read();
                if (ic == -1)
                {
                    break;
                }

                char c = (char)ic;
                await processCharAsync(c);
            }
        }
        else
        {
            while (!ct.IsCancellationRequested)
            {
                int ic = Read();
                if (ic == -1)
                {
                    break;
                }

                if (_stop)
                {
                    break;
                }

                await processCharAsync((char)ic);
            }

            if (!_stop)
            {
                while (_lookaheadBuffer.Count > 0)
                {
                    char toProcess = _lookaheadBuffer.Dequeue();
                    await processCharAsync(toProcess);
                }
            }

            if (_stop)
            {
                StripFinalLineFeed();
            }
        }
    }

    internal override int Read()
    {
        if (delLength == 0)
        {
            var ic = base.Read();
            return ic;
        }

        for (var i = _lookaheadBuffer.Count; _lookaheadBuffer.Count < delLength; i++)
        {
            var p = PeekAhead(i);
            if (p == '\0')
            {
                return base.Read();
            }
        }

        if (_lookaheadBuffer.IsEqualTo(delimiter))
        {
            _stop = true;
            _lookaheadBuffer.Clear();
            return '\0';
        }
        return base.Read();
    }

    private void SetDelimiter(string? stopDelimiter)
    {
        if (stopDelimiter is null)
        {
            return;
        }

        delimiter = stopDelimiter;
        delLength = delimiter.Length;
    }

    private void StripFinalLineFeed()
    {
        if (_buffer.Length > 0)
        {
            if (_buffer[_buffer.Length - 1] == '\n')
            {
                _buffer.Length -= 1;
                if (_buffer.Length > 0 && _buffer[_buffer.Length - 1] == '\r')
                {
                    _buffer.Length -= 1;
                }
            }
            else if (_buffer[_buffer.Length - 1] == '\r')
            {
                _buffer.Length -= 1;
            }
        }
    }
}
