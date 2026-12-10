using System.Text;
using NTokenizers.Markdown.Metadata;

namespace NTokenizers.ToHtml.Writers;

/// <summary>
/// Writer for inline tokens inside Markdown indented code blocks. The content is literal:
/// each Text token is written escaped with preserved line breaks (no br conversion, no span).
/// </summary>
internal sealed class IndentedCodeBlockHtmlWriter : BaseHtmlWriter, IAdditionalCssWriter
{
    /// <inheritdoc cref="IAdditionalCssWriter.WriteAdditionalCss"/>
    void IAdditionalCssWriter.WriteAdditionalCss(StringBuilder css)
    {
    }

    internal async Task WriteContentAsync(IndentedCodeBlockMetadata metadata, TextWriter writer, CancellationToken ct = default)
    {
        await writer.WriteAsync("<pre><code>");
        await metadata.ParseInlinesAsync(async token => await WriteValueAsync(writer, token.Value, null, inPreBlock: true));
        // The block's content ends with a line break, whether or not the input's last line had
        // one: that is how a code block renders (CommonMark reference output for every indented
        // code example). The block-separator whitespace contract keeps the input's own line
        // ending out of the content tokens (it is separation), so the writer owns this break
        // as part of the <pre> layout.
        await writer.WriteAsync("\n");
        await writer.WriteAsync("</code></pre>");
    }
}
