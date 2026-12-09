using System.Text;
using NTokenizers.Markdown.Metadata;

namespace NTokenizers.ToHtml.Writers;

/// <summary>
/// Writer for footnote definition tokens. Writes the <c>&lt;div class="footnote"
/// id="fn-id"&gt;</c> container, a visible identifier line that mirrors the reference marker
/// and links back to it, and dispatches the definition content through the shared
/// <see cref="MarkdownBlockTokenDispatcher"/>, so the content (a full markdown sub-document:
/// paragraphs, lists, and nested constructs) renders exactly like top-level content. The
/// container is a <c>&lt;div&gt;</c> because its content is block-level (a <c>&lt;p&gt;</c>
/// cannot hold paragraphs or lists). The closing <c>&lt;/div&gt;</c> is written when the
/// content sub-document completes: the nested tokenizer stops at the blank line, the next
/// definition line, or end of stream.
/// </summary>
internal sealed class FootnoteDefinitionHtmlWriter : AbstractMetadataToHtmlWriter<FootnoteDefinitionMetadata>
{
    internal override void WriteAdditionalCss(StringBuilder css)
    {
    }

    internal override async Task WriteContentAsync(FootnoteDefinitionMetadata metadata, TextWriter writer, CancellationToken ct = default)
    {
        var dispatcher = new MarkdownBlockTokenDispatcher();
        var id = BaseHtmlWriter.EscapeHtml(metadata.Id);
        await writer.WriteAsync($"<div class=\"footnote\" id=\"fn-{id}\">\n");
        // The identifier makes the reference/definition pairing visible in the rendered
        // document: it mirrors the reference marker and links back to the reference anchor.
        await writer.WriteAsync($"<p class=\"footnote-label\"><a href=\"#fnref-{id}\">[{id}]</a></p>\n");

        // Content tokens arrive in stream order as the definition is tokenized; each dispatch
        // is awaited before the next token arrives.
        await metadata.ParseInlinesAsync(async token =>
        {
            await dispatcher.WriteTokenAsync(token, writer, ct);
        });

        // A closed paragraph inside the definition is separated from the closing tag by a
        // line break; at end of content no trailing line break is emitted.
        await dispatcher.FlushPendingBlockBreak(writer, ct);
        await writer.WriteAsync("</div>");
    }
}