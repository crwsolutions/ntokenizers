namespace NTokenizers.Markdown.Metadata;

/// <summary>
/// Metadata for emoji tokens, containing the emoji name.
/// </summary>
/// <param name="Name">The emoji name (e.g., "wink").</param>
public sealed class EmojiMetadata(string Name) : Core.Metadata
{
    /// <summary>
    /// Gets the emoji name.
    /// </summary>
    public string Name { get; } = Name;

    /// <summary>
    /// Resolves this metadata's emoji name to the emoji character(s).
    /// </summary>
    /// <param name="emoji">
    /// When this method returns <see langword="true"/>, the resolved emoji as a string
    /// (possibly a multi-code-point sequence, e.g. <c>heart</c> is U+2764 U+FE0F);
    /// otherwise an empty string.
    /// </param>
    /// <returns>
    /// <see langword="true"/> if the name is a known shortcode; <see langword="false"/>
    /// otherwise. Callers should keep their own fallback behavior (e.g. writing the
    /// name verbatim) when it returns <see langword="false"/>.
    /// </returns>
    /// <remarks>
    /// The shortcode mapping lives in the internal emoji registry; this method is the
    /// entry point for emoji tokens carrying this metadata.
    /// </remarks>
    public bool TryGetUnicode(out string emoji) => EmojiUnicode.TryGetUnicode(Name, out emoji);
}
