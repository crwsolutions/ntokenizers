using System.Text;
using NTokenizers.Core;
using NTokenizers.Markdown.Metadata;

namespace NTokenizers.Markdown;

/// <summary>
/// Abstract base class for markdown tokenizers that provides common functionality for parsing markdown text streams.
/// </summary>
public abstract class BaseMarkdownTokenizer : BaseTokenizer<MarkdownToken>
{
    /// <summary>
    /// Checks whether the buffered text ends with a word character (letter, digit, or underscore).
    /// Used to determine if an emphasis delimiter is left-flanking.
    /// </summary>
    private bool PrecededByWordCharacter()
    {
        if (_buffer.Length == 0)
        {
            return false;
        }
        return char.IsLetterOrDigit(_buffer[_buffer.Length - 1]) || _buffer[_buffer.Length - 1] == '_';
    }

    internal async Task<bool> TryParseBoldOrItalicAsync()
    {
        // Check for *** (bold italic with asterisks), but not four or more
        // (which should be handled as nested bold). Only opens bold italic when
        // not preceded by a word character (left-flanking rule). If the closing
        // delimiter is ** instead of ***, fall back to bold with the extra * as text.
        if (PeekAhead(0) == '*' && PeekAhead(1) == '*' && PeekAhead(2) == '*' && PeekAhead(3) != '*'
            && !PrecededByWordCharacter())
        {
            var content = new StringBuilder();
            int i = 3;
            while (PeekAhead(i) != '\0')
            {
                if (PeekAhead(i) == '*' && PeekAhead(i + 1) == '*' && PeekAhead(i + 2) == '*')
                {
                    // Closing ***, emit bold italic
                    await EmitTextAsync();
                    Consume(i + 3);
                    await _onToken(new MarkdownToken(MarkdownTokenType.BoldItalic, content.ToString()));
                    return true;
                }
                if (PeekAhead(i) == '*' && PeekAhead(i + 1) == '*' && PeekAhead(i + 2) != '*')
                {
                    // Closing **, fall back to bold with leading * as text
                    await EmitTextAsync();
                    Consume(i + 2);
                    await _onToken(new MarkdownToken(MarkdownTokenType.Bold, "*" + content.ToString()));
                    return true;
                }
                i += AppendScanned(content, i);
            }

            return false;
        }

        // Check for **
        if (PeekAhead(0) == '*' && PeekAhead(1) == '*')
        {
            // Read bold text until closing **
            var boldText = new StringBuilder();
            int i = 2;
            while (PeekAhead(i) != '\0')
            {
                if (PeekAhead(i) == '*' && PeekAhead(i + 1) == '*')
                {
                    await EmitTextAsync();
                    Consume(i + 2);
                    await _onToken(new MarkdownToken(MarkdownTokenType.Bold, boldText.ToString()));
                    return true;
                }
                i += AppendScanned(boldText, i);
            }

            return false;
        }

        // Check for a single *. A run of two or more belongs to the longer branches above, so
        // this branch requires the run to stop after one: otherwise a failed ** attempt would
        // fall through here and read the rest of its own opening run as the closing delimiter.
        if (PeekAhead(0) == '*' && PeekAhead(1) != '*')
        {
            // Read italic text until closing *
            var italicText = new StringBuilder();
            int i = 1;
            while (PeekAhead(i) != '\0')
            {
                if (PeekAhead(i) == '*')
                {
                    await EmitTextAsync();
                    Consume(i + 1);
                    await _onToken(new MarkdownToken(MarkdownTokenType.Italic, italicText.ToString()));
                    return true;
                }
                i += AppendScanned(italicText, i);
            }

            return false;
        }

        // Underscores between word characters are literal, not emphasis delimiters.
        if (PeekAhead(0) == '_' && PrecededByWordCharacter())
        {
            return false;
        }

        // Check for ___ (bold italic with underscores), but not four or more.
        if (PeekAhead(0) == '_' && PeekAhead(1) == '_' && PeekAhead(2) == '_' && PeekAhead(3) != '_')
        {
            var content = new StringBuilder();
            int i = 3;
            while (PeekAhead(i) != '\0')
            {
                if (PeekAhead(i) == '_' && PeekAhead(i + 1) == '_' && PeekAhead(i + 2) == '_')
                {
                    await EmitTextAsync();
                    Consume(i + 3);
                    await _onToken(new MarkdownToken(MarkdownTokenType.BoldItalic, content.ToString()));
                    return true;
                }
                if (PeekAhead(i) == '_' && PeekAhead(i + 1) == '_' && PeekAhead(i + 2) != '_')
                {
                    await EmitTextAsync();
                    Consume(i + 2);
                    await _onToken(new MarkdownToken(MarkdownTokenType.Bold, "_" + content.ToString()));
                    return true;
                }
                i += AppendScanned(content, i);
            }

            return false;
        }

        // Handle __bold__ syntax
        if (PeekAhead(0) == '_' && PeekAhead(1) == '_')
        {
            var boldText = new StringBuilder();
            int i = 2;
            while (PeekAhead(i) != '\0')
            {
                if (PeekAhead(i) == '_' && PeekAhead(i + 1) == '_')
                {
                    await EmitTextAsync();
                    Consume(i + 2);
                    await _onToken(new MarkdownToken(MarkdownTokenType.Bold, boldText.ToString()));
                    return true;
                }
                i += AppendScanned(boldText, i);
            }

            return false;
        }

        // Handle _italic_ syntax
        if (PeekAhead(0) == '_' && PeekAhead(1) != '_')
        {
            var italicText = new StringBuilder();
            int i = 1;
            while (PeekAhead(i) != '\0')
            {
                // An underscore flanked by word characters on both sides cannot close
                // emphasis (CommonMark: such a run is both-flanking and not followed by
                // punctuation), so it stays literal inside the open emphasis.
                bool bothFlanking = italicText.Length > 0
                    && char.IsLetterOrDigit(italicText[italicText.Length - 1])
                    && char.IsLetterOrDigit(PeekAhead(i + 1));
                if (PeekAhead(i) == '_' && !bothFlanking)
                {
                    await EmitTextAsync();
                    Consume(i + 1);
                    await _onToken(new MarkdownToken(MarkdownTokenType.Italic, italicText.ToString()));
                    return true;
                }

                i += AppendScanned(italicText, i);
            }

            return false;
        }

        return false;
    }

    internal async Task<bool> TryParseInlineCodeAsync()
    {
        if (Peek() != '`') return false;

        // Count the opening backtick run. The closing delimiter must be a backtick run of the
        // same length; shorter runs inside the code span are content and must not close it.
        int openLength = 0;
        while (PeekAhead(openLength) == '`')
        {
            openLength++;
        }

        // Scan the span (whitespace and line breaks are content) for a backtick run of exactly
        // the opening length. Nothing is read while scanning: the characters are only looked at.
        var code = new StringBuilder();
        int i = openLength;
        int closeAt = -1;
        while (PeekAhead(i) != '\0')
        {
            char c = PeekAhead(i);
            if (c != '`')
            {
                code.Append(c);
                i++;
                continue;
            }

            int runLength = 1;
            while (PeekAhead(i + runLength) == '`')
            {
                runLength++;
            }

            if (runLength == openLength)
            {
                closeAt = i + runLength;
                break;
            }

            code.Append('`', runLength);
            i += runLength;
        }

        // No closing run: the opening backtick(s) are unpaired, so this is literal text.
        if (closeAt < 0)
        {
            return false;
        }

        await EmitTextAsync();
        Consume(closeAt);
        await _onToken(new MarkdownToken(MarkdownTokenType.CodeInline, code.ToString()));
        return true;
    }

    internal async Task<bool> TryParseLinkAsync()
    {
        if (Peek() != '[') return false;

        // Look ahead for ]( pattern
        int pos = 1;
        while (PeekAhead(pos) != '\0' && PeekAhead(pos) != '\n' && PeekAhead(pos) != ']')
            pos++;

        if (PeekAhead(pos) != ']' || PeekAhead(pos + 1) != '(')
            return false;

        await EmitTextAsync();
        Read(); // Consume [

        // Read link text
        var linkText = new StringBuilder();
        while (Peek() != -1 && Peek() != ']')
        {
            linkText.Append((char)Read());
        }

        if (Peek() != ']') return false;
        Read(); // Consume ]

        if (Peek() != '(') return false;
        Read(); // Consume (

        // Read URL until unescaped ) or ", or until a ' or ( opens an inline title
        var url = new StringBuilder();
        while (Peek() != -1)
        {
            if (Peek() == '\\' && AsciiPunctuation.Contains((char)PeekAhead(1)))
            {
                Read(); // Consume backslash
                url.Append((char)Read()); // Keep escaped char
            }
            else if (Peek() == ')' || Peek() == '"')
            {
                break;
            }
            else if ((Peek() == '\'' || Peek() == '(') && OpensTitleAfterWhitespace(url))
            {
                // A ' or ( after whitespace that follows destination content opens an
                // inline title (CommonMark 0.31.2); elsewhere it is destination content.
                break;
            }
            else
            {
                url.Append((char)Read());
            }
        }

        var rawUrl = url.ToString().Trim();
        var isBracketed = rawUrl.Length >= 2 && rawUrl[0] == '<' && rawUrl[rawUrl.Length - 1] == '>';
        var urlStr = isBracketed ? rawUrl.Substring(1, rawUrl.Length - 2) : rawUrl;
        string? title = null;

        // Check for optional title: "…, '…' or (…) delimiters (CommonMark 0.31.2)
        int titleDelimiter = Peek();
        if (titleDelimiter == '"' || titleDelimiter == '\'' || titleDelimiter == '(')
        {
            Read(); // Consume opening delimiter
            title = ReadInlineTitle((char)titleDelimiter);

            // Skip optional whitespace between title and closing )
            while (Peek() == ' ')
                Read();
        }

        if (Peek() == ')')
            Read(); // Consume )

        var value = string.IsNullOrEmpty(title)
            ? $"[{linkText}]({rawUrl})"
            : $"[{linkText}]({rawUrl} \"{title}\")";

        await _onToken(new MarkdownToken(
            MarkdownTokenType.Link,
            value,
            new LinkMetadata(urlStr, linkText.Length > 0 ? linkText.ToString().Trim() : null, title, isBracketed)
        ));

        return true;
    }

    /// <summary>
    /// Parses a footnote reference <c>[^id]</c> at the current position and emits a
    /// FootnoteReference token whose value and metadata carry the identifier. The
    /// identifier is a non-empty run of letters, digits, '-' and '_'; anything else (an
    /// empty or invalid id, a missing ']' on the same line) leaves the '[' as literal
    /// text. A ']' directly followed by '(' is a link attempt and is left to the link
    /// parser, so "[^a](url)" parses as a link with the text "^a".
    /// </summary>
    internal async Task<bool> TryParseFootnoteReferenceAsync()
    {
        if (Peek() != '[' || PeekAhead(1) != '^') return false;

        var id = new StringBuilder();
        int pos = 2;
        while (true)
        {
            char c = PeekAhead(pos);
            if (c == ']')
            {
                if (PeekAhead(pos + 1) == '(') return false; // a link attempt, not a reference
                break;
            }
            if (!IsFootnoteIdChar(c)) return false;
            id.Append(c);
            pos++;
        }

        if (id.Length == 0) return false;

        await EmitTextAsync();
        for (int i = 0; i <= pos; i++)
        {
            Read(); // consume "[^id]"
        }

        var idString = id.ToString();
        await _onToken(new MarkdownToken(MarkdownTokenType.FootnoteReference, idString, new FootnoteMetadata(idString)));
        return true;
    }

    /// <summary>
    /// Whether a character may appear in a footnote identifier: an ASCII letter, digit,
    /// '-' or '_'.
    /// </summary>
    internal static bool IsFootnoteIdChar(char c) =>
        (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c is '-' or '_';

    internal async Task<bool> TryParseImageAsync()
    {
        if (PeekAhead(0) != '!' || PeekAhead(1) != '[')
            return false;

        // Validate with lookahead before consuming anything: an inline image needs the ']'
        // that closes the alt text to be immediately followed by '('. A reference-style
        // image (e.g. ![alt][id] or the shortcut form ![alt]) has no '(', so its raw source
        // must pass through verbatim as text, exactly like reference-style links. Scanning
        // with PeekAhead keeps the source untouched when this check fails.
        int pos = 2;
        while (PeekAhead(pos) != '\0' && PeekAhead(pos) != ']')
            pos++;

        if (PeekAhead(pos) != ']' || PeekAhead(pos + 1) != '(')
            return false;

        await EmitTextAsync();
        Read(); // Consume !
        Read(); // Consume [

        // Read alt text (the validated ']' closes it)
        var altText = new StringBuilder();
        while (Peek() != -1 && Peek() != ']')
        {
            altText.Append((char)Read());
        }

        Read(); // Consume ]
        Read(); // Consume (

        // Read URL until unescaped ) or ", or until a ' or ( opens an inline title
        var url = new StringBuilder();
        while (Peek() != -1)
        {
            if (Peek() == '\\' && AsciiPunctuation.Contains((char)PeekAhead(1)))
            {
                Read(); // Consume backslash
                url.Append((char)Read()); // Keep escaped char
            }
            else if (Peek() == ')' || Peek() == '"')
            {
                break;
            }
            else if ((Peek() == '\'' || Peek() == '(') && OpensTitleAfterWhitespace(url))
            {
                // A ' or ( after whitespace that follows destination content opens an
                // inline title (CommonMark 0.31.2); elsewhere it is destination content.
                break;
            }
            else
            {
                url.Append((char)Read());
            }
        }

        var rawUrl = url.ToString().Trim();
        var isBracketed = rawUrl.Length >= 2 && rawUrl[0] == '<' && rawUrl[rawUrl.Length - 1] == '>';
        var urlStr = isBracketed ? rawUrl.Substring(1, rawUrl.Length - 2) : rawUrl;

        // Extension: an image destination may carry a trailing =WIDTHxHEIGHT dimension
        // suffix (markdown-it-imsize notation). Only bare destinations are searched; inside
        // <...> the content stays the destination verbatim. The suffix stays in rawUrl so
        // the token Value roundtrips the input.
        int? width = null;
        int? height = null;
        if (!isBracketed && TryParseImageDimensions(urlStr, out var dims))
        {
            urlStr = dims!.Value.Destination;
            width = dims.Value.Width;
            height = dims.Value.Height;
        }

        string? title = null;

        // Check for optional title: "…, '…' or (…) delimiters (CommonMark 0.31.2)
        int titleDelimiter = Peek();
        if (titleDelimiter == '"' || titleDelimiter == '\'' || titleDelimiter == '(')
        {
            Read(); // Consume opening delimiter
            title = ReadInlineTitle((char)titleDelimiter);

            // Skip optional whitespace between title and closing )
            while (Peek() == ' ')
                Read();
        }

        if (Peek() == ')')
            Read(); // Consume )

        var value = string.IsNullOrEmpty(title)
            ? $"![{altText}]({rawUrl})"
            : $"![{altText}]({rawUrl} \"{title}\")";

        await _onToken(new MarkdownToken(
            MarkdownTokenType.Image,
            value,
            new LinkMetadata(urlStr, altText.Length > 0 ? altText.ToString().Trim() : null, title, isBracketed, Width: width, Height: height)
        ));

        return true;
    }

    /// <summary>
    /// Attempts to parse a trailing <c>=WIDTHxHEIGHT</c> dimension suffix from an image
    /// destination (non-CommonMark extension, the markdown-it-imsize notation). The suffix
    /// requires whitespace before the <c>=</c> and is anchored at the end of the
    /// destination, so URLs containing <c>=</c> (e.g. <c>img.png?w=100</c>) are never
    /// affected. Width and/or height are one or more digits — either side may be omitted
    /// (<c>=150x</c>, <c>=x150</c>) — and <c>0</c> is a valid value. Malformed forms
    /// (<c>=x</c>, <c>=150</c>, <c>=150xabc</c>, <c>=1.5x</c>, values that overflow
    /// <see cref="int"/>) leave the destination unchanged: the out parameter is null.
    /// </summary>
    private static bool TryParseImageDimensions(string destination, out (string Destination, int? Width, int? Height)? dims)
    {
        dims = null;
        int eq = destination.LastIndexOf('=');
        if (eq <= 0 || !IsAsciiSpace(destination[eq - 1])) return false;

        int i = eq + 1;
        int wStart = i;
        while (i < destination.Length && destination[i] is >= '0' and <= '9') i++;
        int wEnd = i;
        if (i >= destination.Length || destination[i] != 'x') return false;
        i++;
        int hStart = i;
        while (i < destination.Length && destination[i] is >= '0' and <= '9') i++;
        int hEnd = i;
        if (i != destination.Length) return false; // trailing garbage, e.g. =150xabc
        if (wEnd == wStart && hEnd == hStart) return false; // =x: both sides empty

        int? width = null;
        if (wEnd > wStart)
        {
            if (!int.TryParse(destination.Substring(wStart, wEnd - wStart), out var w)) return false;
            width = w;
        }
        int? height = null;
        if (hEnd > hStart)
        {
            if (!int.TryParse(destination.Substring(hStart, hEnd - hStart), out var h)) return false;
            height = h;
        }

        dims = (destination.Substring(0, eq).TrimEnd(), width, height);
        return true;
    }

    /// <summary>
    /// Whether a destination read so far ends in whitespace and holds at least one
    /// non-whitespace character before it. A <c>'</c> or <c>(</c> at that point opens an
    /// inline title (CommonMark 0.31.2 separates the title from a non-empty destination
    /// with whitespace), while the same characters inside the destination run (as in
    /// <c>/url's</c>) are destination content.
    /// </summary>
    private static bool OpensTitleAfterWhitespace(StringBuilder destination)
    {
        int i = destination.Length - 1;
        if (i < 0 || !IsAsciiSpace(destination[i])) return false;
        while (i >= 0 && IsAsciiSpace(destination[i])) i--;
        return i >= 0;
    }

    private static bool IsAsciiSpace(char c) => c is ' ' or '\t' or '\n' or '\r';

    /// <summary>
    /// Reads an inline title after its opening delimiter has been consumed. <c>"</c> and
    /// <c>'</c> titles end at the matching delimiter; a <c>(</c> title ends at the first
    /// <c>)</c> that balances its inner parentheses. Backslash-escaped punctuation is kept
    /// as the escaped character. The result is trimmed.
    /// </summary>
    private string ReadInlineTitle(char openingDelimiter)
    {
        var title = new StringBuilder();
        int depth = 0;
        while (Peek() != -1)
        {
            if (Peek() == '\\' && AsciiPunctuation.Contains((char)PeekAhead(1)))
            {
                Read(); // Consume backslash
                title.Append((char)Read()); // Keep escaped char
            }
            else if (openingDelimiter == '(' && Peek() == '(')
            {
                depth++;
                title.Append((char)Read());
            }
            else if (openingDelimiter == '(' && Peek() == ')')
            {
                if (depth == 0)
                {
                    Read(); // Consume closing )
                    break;
                }
                depth--;
                title.Append((char)Read());
            }
            else if (Peek() == openingDelimiter)
            {
                Read(); // Consume closing delimiter
                break;
            }
            else
            {
                title.Append((char)Read());
            }
        }
        return title.ToString().Trim();
    }

    internal async Task<bool> TryParseEmojiAsync()
    {
        if (Peek() != ':') return false;

        // Look ahead for closing :
        int pos = 1;
        while (PeekAhead(pos) != '\0' && PeekAhead(pos) != '\n' && PeekAhead(pos) != ':' && pos < 50)
        {
            if (!char.IsLetterOrDigit(PeekAhead(pos)) && PeekAhead(pos) != '_' && PeekAhead(pos) != '-')
                return false;
            pos++;
        }

        if (PeekAhead(pos) != ':' || pos == 1)
            return false;

        await EmitTextAsync();
        Read(); // Consume opening :

        // Read emoji name
        var emojiName = new StringBuilder();
        while (Peek() != -1 && Peek() != ':')
        {
            emojiName.Append((char)Read());
        }

        if (Peek() == ':')
            Read(); // Consume closing :

        await _onToken(new MarkdownToken(
            MarkdownTokenType.Emoji,
            emojiName.ToString(),
            new EmojiMetadata(emojiName.ToString())
        ));

        return true;
    }

    internal async Task<bool> TryParseSubscriptAsync()
    {
        if (Peek() != '~') return false;

        // Read subscript text until closing ~, staying on this line.
        var subText = new StringBuilder();
        int i = 1;
        while (true)
        {
            char c = PeekAhead(i);
            if (c == '\0' || c == '\n')
            {
                break;
            }
            if (c == '~')
            {
                await EmitTextAsync();
                Consume(i + 1);
                await _onToken(new MarkdownToken(MarkdownTokenType.Subscript, subText.ToString()));
                return true;
            }
            subText.Append(c);
            i++;
        }

        return false;
    }

    internal async Task<bool> TryParseSuperscriptAsync()
    {
        if (Peek() != '^') return false;

        // Read superscript text until closing ^, staying on this line.
        var supText = new StringBuilder();
        int i = 1;
        while (true)
        {
            char c = PeekAhead(i);
            if (c == '\0' || c == '\n')
            {
                break;
            }
            if (c == '^')
            {
                await EmitTextAsync();
                Consume(i + 1);
                await _onToken(new MarkdownToken(MarkdownTokenType.Superscript, supText.ToString()));
                return true;
            }
            supText.Append(c);
            i++;
        }

        return false;
    }

    internal async Task<bool> TryParseStrikethroughAsync()
    {
        if (PeekAhead(0) != '~' || PeekAhead(1) != '~')
            return false;

        // Read strikethrough text until closing ~~.
        var delText = new StringBuilder();
        int i = 2;
        while (PeekAhead(i) != '\0')
        {
            if (PeekAhead(i) == '~' && PeekAhead(i + 1) == '~')
            {
                await EmitTextAsync();
                Consume(i + 2);
                await _onToken(new MarkdownToken(MarkdownTokenType.Strikethrough, delText.ToString()));
                return true;
            }
            delText.Append((char)PeekAhead(i));
            i++;
        }

        return false;
    }

    internal async Task<bool> TryParseInsertedTextAsync()
    {
        if (PeekAhead(0) != '+' || PeekAhead(1) != '+')
            return false;

        // Read inserted text until closing ++, staying on this line.
        var insText = new StringBuilder();
        int i = 2;
        while (true)
        {
            char c = PeekAhead(i);
            if (c == '\0' || c == '\n')
            {
                break;
            }
            if (c == '+' && PeekAhead(i + 1) == '+')
            {
                await EmitTextAsync();
                Consume(i + 2);
                await _onToken(new MarkdownToken(MarkdownTokenType.InsertedText, insText.ToString()));
                return true;
            }
            insText.Append(c);
            i++;
        }

        return false;
    }

    // Matches a typographic replacement at the current stream position: the parenthesized
    // abbreviations (c)/(C) → ©, (r)/(R) → ®, (tm)/(TM) → ™, (p)/(P) → §, and +-. On a
    // match, sets the replacement character and the number of characters to consume.
    private static bool TryMatchTypographicReplacement(int c0, int c1, int c2, int c3, out string replacement, out int length)
    {
        replacement = string.Empty;
        length = 0;

        if (c0 == '(')
        {
            if (c2 == ')')
            {
                switch (c1)
                {
                    case 'c':
                    case 'C':
                        replacement = "©";
                        length = 3;
                        return true;
                    case 'r':
                    case 'R':
                        replacement = "®";
                        length = 3;
                        return true;
                    case 'p':
                    case 'P':
                        replacement = "§";
                        length = 3;
                        return true;
                }
            }
            else if ((c1 == 't' && c2 == 'm' && c3 == ')') || (c1 == 'T' && c2 == 'M' && c3 == ')'))
            {
                replacement = "™";
                length = 4;
                return true;
            }
            return false;
        }

        if (c0 == '+' && c1 == '-')
        {
            replacement = "±";
            length = 2;
            return true;
        }

        return false;
    }

    /// <summary>
    /// Parses a typographic replacement: <c>(c)</c>/<c>(C)</c> → ©, <c>(r)</c>/<c>(R)</c> → ®,
    /// <c>(tm)</c>/<c>(TM)</c> → ™, <c>(p)</c>/<c>(P)</c> → §, and <c>+-</c> → ±. The matched
    /// sequence is replaced by a single token whose value is the replacement character. When
    /// the sequence does not match, returns false and the character is left as literal text.
    /// </summary>
    internal async Task<bool> TryParseTypographicReplacementAsync()
    {
        if (!TryMatchTypographicReplacement(PeekAhead(0), PeekAhead(1), PeekAhead(2), PeekAhead(3), out string replacement, out int length))
        {
            return false;
        }

        await EmitTextAsync();
        for (int i = 0; i < length; i++)
        {
            Read();
        }
        await _onToken(new MarkdownToken(MarkdownTokenType.TypographicReplacement, replacement));
        return true;
    }

    internal async Task<bool> TryParseMarkedTextAsync()
    {
        if (PeekAhead(0) != '=' ||
            PeekAhead(1) != '=' ||
            char.IsWhiteSpace(PeekAhead(2)))
        {
            return false;
        }

        // Read marked text until closing ==.
        var markedText = new StringBuilder();
        int i = 2;
        while (PeekAhead(i) != '\0')
        {
            if (PeekAhead(i) == '=' && PeekAhead(i + 1) == '=')
            {
                await EmitTextAsync();
                Consume(i + 2);
                await _onToken(new MarkdownToken(MarkdownTokenType.MarkedText, markedText.ToString()));
                return true;
            }
            markedText.Append((char)PeekAhead(i));
            i++;
        }

        return false;
    }

    internal async Task EmitTextAsync()
    {
        if (_buffer.Length > 0)
        {
            await _onToken(new MarkdownToken(MarkdownTokenType.Text, _buffer.ToString()));
            _buffer.Clear();
        }
    }

    /// <summary>
    /// Consumes the next <paramref name="count"/> characters of the stream, from the start of
    /// the construct including its opening delimiter.
    /// </summary>
    /// <remarks>
    /// Every inline construct validates its closing delimiter with <c>PeekAhead</c> before it
    /// touches the stream, so a construct that does not match simply returns false and the
    /// caller processes the characters as text. Committing the scan is then a plain forward
    /// read of exactly the characters the scan walked over.
    /// </remarks>
    private void Consume(int count)
    {
        for (int i = 0; i < count; i++)
        {
            Read();
        }
    }

    /// <summary>
    /// Appends the character at scan offset <paramref name="offset"/> to <paramref name="content"/>
    /// and returns how many characters it spans.
    /// </summary>
    /// <remarks>
    /// A backslash before an ASCII punctuation character is an escape: the punctuation character
    /// is the content and both characters are consumed. Anything else is content as it is.
    /// </remarks>
    private int AppendScanned(StringBuilder content, int offset)
    {
        if (PeekAhead(offset) == '\\' && AsciiPunctuation.Contains(PeekAhead(offset + 1)))
        {
            content.Append((char)PeekAhead(offset + 1));
            return 2;
        }

        content.Append((char)PeekAhead(offset));
        return 1;
    }

    /// <summary>
    /// CommonMark ASCII punctuation characters that may be backslash-escaped.
    /// </summary>
    private static readonly HashSet<char> AsciiPunctuation = new()
    {
        '!', '"', '#', '$', '%', '&', '\'', '(', ')', '*', '+', ',', '-', '.', '/',
        ':', ';', '<', '=', '>', '?', '@', '[', '\\', ']', '^', '_', '`', '{', '|', '}', '~'
    };

    /// <summary>
    /// Handles backslash-escaped ASCII punctuation. Consumes the backslash and the punctuation character,
    /// emitting only the punctuation character as plain text. A backslash before any other
    /// character (letters, digits, whitespace) is not an escape and is left for the caller to
    /// emit as a literal character.
    /// </summary>
    private bool TryParseBackslashEscape()
    {
        int next = PeekAhead(1);
        if (next == -1) return false;

        char nextCh = (char)next;
        if (!AsciiPunctuation.Contains(nextCh)) return false;

        Read(); // Consume backslash
        Read(); // Consume punctuation
        _buffer.Append(nextCh);
        return true;
    }

    /// <summary>
    /// Parses inline constructs such as bold, italic
    /// </summary>
    internal protected async Task<bool> TryParseInlineConstructAsync(char ch)
    {
        switch (ch)
        {
            case '\\' when TryParseBackslashEscape():
                return true;
            case '*':
                return await TryParseBoldOrItalicAsync();
            case '_':
                return await TryParseBoldOrItalicAsync();
            case '`':
                return await TryParseInlineCodeAsync();
            case '[':
                return await TryParseFootnoteReferenceAsync() || await TryParseLinkAsync();
            case '!' when PeekAhead(1) == '[':
                return await TryParseImageAsync();
            case ':':
                return await TryParseEmojiAsync();
            case '^':
                return await TryParseSuperscriptAsync();
            case '~' when PeekAhead(1) == '~':
                return await TryParseStrikethroughAsync();
            case '~':
                return await TryParseSubscriptAsync();
            case '+' when PeekAhead(1) == '+':
                return await TryParseInsertedTextAsync();
            case '+' when PeekAhead(1) == '-':
                return await TryParseTypographicReplacementAsync();
            case '(':
                return await TryParseTypographicReplacementAsync();
            case '=' when PeekAhead(1) == '=':
                return await TryParseMarkedTextAsync();
            case '<':
                return await TryParseHtmlTagAsync();
            default:
                return false;
        }
    }

    /// <summary>
    /// Parses an autolink or an inline HTML tag at an opening angle bracket.
    /// </summary>
    /// <remarks>
    /// A '&lt;' is treated as an HTML span only when it is followed by a letter, a '/'
    /// (closing tag), or '!' or '?' (declaration/comment/processing instruction); anything
    /// else (e.g. '&lt;33&gt;', '&lt; a&gt;') is plain text. The span is read up to the
    /// first closing '&gt;'. When it is a URI or email autolink a Link token is emitted;
    /// otherwise the span is emitted verbatim as an HtmlTag token (inline raw HTML
    /// pass-through: no tag structure is validated and no markdown is parsed inside the tag).
    /// A run without a closing '&gt;' is plain text. Newlines may occur inside the tag.
    /// </remarks>
    private async Task<bool> TryParseHtmlTagAsync()
    {
        if (Peek() != '<') return false;

        char next = PeekAhead(1);
        if (!char.IsLetter(next) && next != '/' && next != '!' && next != '?')
        {
            return false;
        }

        // Read the span up to the first closing angle bracket, without consuming it.
        var content = new StringBuilder();
        int i = 1;
        while (PeekAhead(i) != '\0' && PeekAhead(i) != '>')
        {
            content.Append((char)PeekAhead(i));
            i++;
        }

        // No closing found: the whole span is plain text and nothing is consumed.
        if (PeekAhead(i) != '>')
        {
            return false;
        }

        await EmitTextAsync();
        Consume(i + 1); // the '<', the span and the '>'

        // An autolink is a bracketed URI or email address.
        if (await TryParseAutolinkAsync(content.ToString()))
        {
            return true;
        }

        await _onToken(new MarkdownToken(MarkdownTokenType.HtmlTag, "<" + content + ">"));
        return true;
    }

    /// <summary>
    /// Checks whether the given span (the characters between the angle brackets of an
    /// autolink candidate) is a URI or email autolink. When it is, a Link token is emitted
    /// (the email gets a mailto: prefix) and true is returned.
    /// </summary>
    /// <remarks>
    /// URI autolinks: a ':' whose scheme starts with a letter, contains only
    /// [a-zA-Z0-9+.-], is at least two characters long, and whose part after the ':' is
    /// non-empty. Email autolinks: exactly one '@' with a non-empty local part and a domain
    /// part containing a '.'. Neither may contain spaces; a backslash disqualifies an
    /// email but is allowed (and percent-encoded by the writer) in a URI.
    /// </remarks>
    private async Task<bool> TryParseAutolinkAsync(string content)
    {
        if (content.Length == 0)
        {
            return false;
        }

        for (int i = 0; i < content.Length; i++)
        {
            if (char.IsWhiteSpace(content[i]) || content[i] == '<' || content[i] == '>')
            {
                return false;
            }
        }

        int at = content.IndexOf('@');
        int colon = content.IndexOf(':');

        // A ':' and no '@' is a URI autolink; an '@' and no ':' is an email autolink.
        // (Both present means a URI autolink, as in MAILTO:FOO@BAR.BAZ.)
        if (colon >= 0 && (at < 0 || colon < at))
        {
            bool schemeValid = colon >= 2
                && char.IsLetter(content[0])
                && content[colon + 1] != '\0';
            for (int i = 1; schemeValid && i < colon; i++)
            {
                char ch = content[i];
                if (!char.IsLetterOrDigit(ch) && ch is not ('+' or '.' or '-'))
                {
                    schemeValid = false;
                }
            }

            if (!schemeValid)
            {
                return false;
            }

            await EmitLinkTokenAsync($"<{content}>", content, content, true);
            return true;
        }

        if (at > 0 && content.Substring(at + 1).Contains('.'))
        {
            if (content.Contains('\\'))
            {
                return false;
            }

            string email = content;
            await EmitLinkTokenAsync($"<{email}>", "mailto:" + email, email, true);
            return true;
        }

        return false;
    }

    private async Task EmitLinkTokenAsync(string value, string url, string text, bool isAutolink)
    {
        await _onToken(new MarkdownToken(MarkdownTokenType.Link, value,
            new LinkMetadata(url, text, null, IsBracketed: false, IsAutolink: isAutolink)));
    }
}
