using NTokenizers.ToHtml;

namespace NTokenizers.Tests.ToHtml;

/// <summary>
/// Tests for typographic replacements ((c), (r), (tm), (p), +- — see issue #75).
/// </summary>
public class TypographicReplacementTests
{
    [Fact]
    public void CopyrightAndTrademark()
    {
        var input = "Copyright (c) 2026 ACME (tm)";
        var html = MarkdownConverter.ToHtml(input).Replace("\r\n", "\n");
        // Deviation: the typographic abbreviations are replaced; the CommonMark spec
        // renders them as literal text.
        Assert.Equal("<p>Copyright © 2026 ACME ™</p>", html);
    }

    [Fact]
    public void AllMappings()
    {
        var input = "(c) (C) (r) (R) (tm) (TM) (p) (P) +-";
        var html = MarkdownConverter.ToHtml(input).Replace("\r\n", "\n");
        // Deviation: the typographic abbreviations are replaced; the CommonMark spec
        // renders them as literal text.
        Assert.Equal("<p>© © ® ® ™ ™ § § ±</p>", html);
    }

    [Fact]
    public void PlusMinusWithText()
    {
        var input = "+-30 degrees";
        var html = MarkdownConverter.ToHtml(input).Replace("\r\n", "\n");
        // Deviation: +- is replaced; the CommonMark spec renders it as literal text.
        Assert.Equal("<p>±30 degrees</p>", html);
    }

    [Fact]
    public void ReplacementInsideHeading()
    {
        var input = "# ACME (R)";
        var html = MarkdownConverter.ToHtml(input).Replace("\r\n", "\n");
        // Deviation: the typographic abbreviation is replaced; the CommonMark spec
        // renders it as literal text.
        Assert.Equal("<h1>ACME ®</h1>", html);
    }

    [Fact]
    public void UnknownSequencesStayLiteral()
    {
        var input = "(x) (Tm) (tm +x";
        var html = MarkdownConverter.ToHtml(input).Replace("\r\n", "\n");
        // Only the documented sequences are replaced; unknown ones stay literal.
        Assert.Equal("<p>(x) (Tm) (tm +x</p>", html);
    }

    [Fact]
    public void NotReplacedInsideCodeSpan()
    {
        var input = "``(c)``";
        var html = MarkdownConverter.ToHtml(input).Replace("\r\n", "\n");
        // Deviation: code spans preserve their content exactly; the sequence is not replaced.
        Assert.Equal("<p><code>(c)</code></p>", html);
    }
}