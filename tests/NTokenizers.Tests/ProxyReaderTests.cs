using NTokenizers.Core;

namespace NTokenizers.Tests;

public class ProxyReaderTests
{
    private static ProxyReader CreateProxy(string input) => new(new StringReader(input));

    [Fact]
    public void Read_RecordsEveryCharacter()
    {
        var proxy = CreateProxy("abc");

        Assert.Equal('a', proxy.Read());
        Assert.Equal("a", proxy.CapturedText);
        Assert.Equal('b', proxy.Read());
        Assert.Equal('c', proxy.Read());
        Assert.Equal("abc", proxy.CapturedText);
    }

    [Fact]
    public void Peek_DoesNotRecord()
    {
        var proxy = CreateProxy("ab");

        Assert.Equal('a', proxy.Peek());
        Assert.Equal('a', proxy.Peek());
        Assert.Equal(string.Empty, proxy.CapturedText);

        Assert.Equal('a', proxy.Read());
        Assert.Equal("a", proxy.CapturedText);
    }

    [Fact]
    public void EndOfStream_IsNotRecorded()
    {
        var proxy = CreateProxy(string.Empty);

        Assert.Equal(-1, proxy.Read());
        Assert.Equal(-1, proxy.Peek());
        Assert.Equal(string.Empty, proxy.CapturedText);
    }
}