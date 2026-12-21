namespace NTokenizers.Markdown.Metadata;

/// <summary>
/// Metadata for link and image tokens, containing URL, optional text, and optional title.
/// </summary>
/// <param name="Url">The URL, without surrounding angle brackets when present.</param>
/// <param name="Text">Optional link text or alt text.</param>
/// <param name="Title">Optional title.</param>
/// <param name="IsBracketed">True when the destination was enclosed in angle brackets.</param>
/// <param name="IsAutolink">True when the link was an angle-bracketed autolink (URI or email).</param>
/// <param name="Width">For image tokens: the width parsed from a <c>=WIDTHxHEIGHT</c> dimension suffix (extension), or null when absent.</param>
/// <param name="Height">For image tokens: the height parsed from a <c>=WIDTHxHEIGHT</c> dimension suffix (extension), or null when absent.</param>
public sealed class LinkMetadata(string Url, string? Text = null, string? Title = null, bool IsBracketed = false, bool IsAutolink = false, int? Width = null, int? Height = null) : Core.Metadata
{
    /// <summary>
    /// Gets the URL associated with the link or image.
    /// </summary>
    public string Url { get; } = Url;

    /// <summary>
    /// Gets the optional link text or alt text.
    /// </summary>
    public string? Text { get; } = Text;

    /// <summary>
    /// Gets the optional title associated with the link or image.
    /// </summary>
    public string? Title { get; } = Title;

    /// <summary>
    /// Gets a value indicating whether the destination was enclosed in angle brackets.
    /// </summary>
    public bool IsBracketed { get; } = IsBracketed;

    /// <summary>
    /// Gets a value indicating whether the link was an angle-bracketed autolink (URI or email).
    /// </summary>
    public bool IsAutolink { get; } = IsAutolink;

    /// <summary>
    /// Gets the width parsed from a <c>=WIDTHxHEIGHT</c> dimension suffix on an image
    /// destination (non-CommonMark extension), or null when no width was specified or the
    /// token is a link.
    /// </summary>
    public int? Width { get; } = Width;

    /// <summary>
    /// Gets the height parsed from a <c>=WIDTHxHEIGHT</c> dimension suffix on an image
    /// destination (non-CommonMark extension), or null when no height was specified or the
    /// token is a link.
    /// </summary>
    public int? Height { get; } = Height;
}