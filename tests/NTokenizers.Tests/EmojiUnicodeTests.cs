using System.Reflection;
using NTokenizers.Markdown.Metadata;

namespace NTokenizers.Tests;

/// <summary>
/// Tests for the emoji shortcode resolution (see issue #78), exercised through the
/// public entry point <see cref="EmojiMetadata.TryGetUnicode"/>.
/// </summary>
public class EmojiUnicodeTests
{
    [Fact]
    public void KnownNameResolves()
    {
        Assert.True(new EmojiMetadata("smile").TryGetUnicode(out var emoji));
        Assert.Equal("😄", emoji);
    }

    [Fact]
    public void MultiCodePointEmojiResolveIntact()
    {
        // heart is U+2764 U+FE0F: a multi-code-point sequence that must survive intact.
        Assert.True(new EmojiMetadata("heart").TryGetUnicode(out var emoji));
        Assert.Equal("\u2764\uFE0F", emoji);
        Assert.Equal(2, emoji.Length);
    }

    [Fact]
    public void UnknownNameReturnsFalse()
    {
        Assert.False(new EmojiMetadata("not_a_real_emoji").TryGetUnicode(out var emoji));
        Assert.Equal(string.Empty, emoji);
    }

    [Fact]
    public void OnlyBareLowercaseNamesResolve()
    {
        // Strict single shape: no colons, no uppercase, no surrounding whitespace.
        Assert.False(new EmojiMetadata(":smile:").TryGetUnicode(out _));
        Assert.False(new EmojiMetadata("Smile").TryGetUnicode(out _));
        Assert.False(new EmojiMetadata("SMILE").TryGetUnicode(out _));
        Assert.False(new EmojiMetadata(" smile").TryGetUnicode(out _));
        Assert.False(new EmojiMetadata("smile ").TryGetUnicode(out _));
    }

    [Fact]
    public void AllKeysAreLowercaseAndMatchParserCharacterSet()
    {
        // The lookup keys must match exactly what BaseMarkdownTokenizer.TryParseEmojiAsync
        // accepts and stores in EmojiMetadata.Name: [a-z0-9_-], no colons. The registry is
        // internal, so its map is inspected via reflection.
        var registryType = typeof(EmojiMetadata).Assembly.GetType("NTokenizers.Markdown.EmojiUnicode");
        Assert.NotNull(registryType);
        var field = registryType!.GetField("Map", BindingFlags.NonPublic | BindingFlags.Static);
        Assert.NotNull(field);
        var map = (Dictionary<string, string>)field!.GetValue(null)!;
        Assert.NotEmpty(map);
        foreach (var key in map.Keys)
        {
            Assert.Matches("^[a-z0-9_-]+$", key);
            Assert.False(map[key].Length == 0);
        }
    }
}