using System.Text;
using NTokenizers.Markdown.Metadata;

namespace NTokenizers.ToHtml.Writers;

/// <summary>
/// Writer for custom container tokens. Writes the <c>&lt;div class="tok-container
/// tok-container-{name}"&gt;</c> container (the name class is lowercased, so the built-in
/// callout palettes match regardless of case) and dispatches the container content through the
/// shared <see cref="MarkdownBlockTokenDispatcher"/>, so the content (a full markdown
/// sub-document: paragraphs, block constructs, and nested containers) renders exactly like
/// top-level content. The closing <c>&lt;/div&gt;</c> is written when the content
/// sub-document completes: the nested tokenizer stops at the closing <c>:::</c> line (or at
/// end of stream when the container is unclosed).
/// </summary>
internal sealed class CustomContainerHtmlWriter : AbstractMetadataToHtmlWriter<CustomContainerMetadata>
{
    internal override void WriteAdditionalCss(StringBuilder css)
    {
    }

    internal override async Task WriteContentAsync(CustomContainerMetadata metadata, TextWriter writer, CancellationToken ct = default)
    {
        var dispatcher = new MarkdownBlockTokenDispatcher();
        var cssClass = metadata.Name.ToLowerInvariant();
        await writer.WriteAsync($"<div class=\"tok-container tok-container-{BaseHtmlWriter.EscapeHtml(cssClass)}\">\n");

        // Content tokens arrive in stream order as the container is tokenized; each dispatch
        // is awaited before the next token arrives.
        await metadata.ParseInlinesAsync(async token =>
        {
            await dispatcher.WriteTokenAsync(token, writer, ct);
        });

        // A closed paragraph inside the container is separated from the closing tag by a
        // line break; at end of content no trailing line break is emitted.
        await dispatcher.FlushPendingBlockBreak(writer, ct);
        await writer.WriteAsync("</div>");
    }
}