namespace NTokenizers.Markdown;

/// <summary>
/// Represents the type of a Markdown token.
/// </summary>
public enum MarkdownTokenType
{
    /// <summary>
    /// Represents plain text content.
    /// </summary>
    Text,

    /// <summary>
    /// Represents bold text. Value contains only the text content without ** markers.
    /// </summary>
    Bold,

    /// <summary>
    /// Represents italic text. Value contains only the text content without * markers.
    /// </summary>
    Italic,

    /// <summary>
    /// Represents bold italic text. Value contains only the text content without *** or ___ markers.
    /// </summary>
    BoldItalic,

    /// <summary>
    /// Represents a heading. Value contains only the heading text without # markers. Level is stored in Metadata.
    /// </summary>
    Heading,

    /// <summary>
    /// Represents a horizontal rule (--- or ***).
    /// </summary>
    HorizontalRule,

    /// <summary>
    /// Represents a typographic replacement. Value contains the replacement character:
    /// (c)/(C) → ©, (r)/(R) → ®, (tm)/(TM) → ™, (p)/(P) → §, +- → ±.
    /// </summary>
    TypographicReplacement,

    /// <summary>
    /// Represents a blockquote. Value is empty; the content is streamed as tokens through
    /// the metadata's inline token handler (a full markdown sub-document, including nested
    /// blockquotes).
    /// </summary>
    Blockquote,

    /// <summary>
    /// Represents an unordered list item. Value contains the item text without +, -, * markers.
    /// </summary>
    UnorderedListItem,

    /// <summary>
    /// Represents an ordered list item. Value contains the item text without number prefix. Item number is stored in Metadata.
    /// </summary>
    OrderedListItem,

    /// <summary>
    /// Represents the start of a list. Value is empty; <see cref="Metadata.ListMetadata"/>
    /// carries the list kind (ordered or unordered).
    /// </summary>
    ListStart,

    /// <summary>
    /// Represents the end of a list. Value is empty; <see cref="Metadata.ListMetadata"/>
    /// carries the list kind matching the corresponding <see cref="ListStart"/>.
    /// </summary>
    ListEnd,

    /// <summary>
    /// Represents inline code. Value contains the code content without ` markers.
    /// </summary>
    CodeInline,

    /// <summary>
    /// Represents a code block. Value contains the code content without ``` markers. Language is stored in Metadata.
    /// </summary>
    CodeBlock,

    /// <summary>
    /// Represents a table. Value is empty. Table structure stored in Metadata.
    /// </summary>
    Table,

    /// <summary>
    /// Represents a table row. Value is empty. Row position stored in Metadata.
    /// </summary>
    TableRow,

    /// <summary>
    /// Represents a table cell. Value contains the cell content without | delimiters. Position and alignment stored in Metadata.
    /// </summary>
    TableCell,


    /// <summary>
    /// Represents table column alignments. Value is empty. Alignments stored in Metadata.
    /// </summary>
    TableAlignments,

    /// <summary>
    /// Represents a link. Value contains the link text without [ ] markers. URL and title stored in Metadata.
    /// </summary>
    Link,

    /// <summary>
    /// Represents an image. Value contains the alt text without ![ ] markers. URL, title and optional =WxH dimensions stored in Metadata.
    /// </summary>
    Image,

    /// <summary>
    /// Represents an emoji. Value contains the emoji name without : markers, stored in Metadata as well.
    /// </summary>
    Emoji,

    /// <summary>
    /// Represents subscript text. Value contains only the subscript content without ^ markers.
    /// </summary>
    Subscript,

    /// <summary>
    /// Represents superscript text. Value contains only the superscript content without ~ markers.
    /// </summary>
    Superscript,

    /// <summary>
    /// Represents inserted text. Value contains only the content without ++ markers.
    /// </summary>
    InsertedText,

    /// <summary>
    /// Represents marked text. Value contains only the content without == markers.
    /// </summary>
    MarkedText,

    /// <summary>
    /// Represents strikethrough text. Value contains only the content without ~~ markers.
    /// </summary>
    Strikethrough,

    /// <summary>
    /// Represents a footnote reference. Value contains the reference ID without [^ ] markers.
    /// </summary>
    FootnoteReference,

    /// <summary>
    /// Represents a footnote definition. Value is empty; the definition content is streamed as
    /// a markdown sub-document through FootnoteDefinitionMetadata. ID stored in Metadata.
    /// </summary>
    FootnoteDefinition,

    /// <summary>
    /// Represents a custom container opened by a <c>::: name</c> line. Value contains the
    /// container name without ::: markers; <see cref="Metadata.CustomContainerMetadata"/>
    /// carries the name and streams the container content as a full markdown sub-document
    /// (paragraphs, block constructs, and nested containers) through the metadata's inline
    /// token handler. The content stops at the closing <c>:::</c> line, which emits no token
    /// of its own; an unclosed container runs to end of stream.
    /// </summary>
    CustomContainer,

    /// <summary>
    /// Represents an HTML tag. Value contains the complete tag including &lt; &gt; markers as they are part of HTML syntax.
    /// </summary>
    HtmlTag,

    /// <summary>
    /// Represents the start of a paragraph block. Value is empty. Metadata is null.
    /// A paragraph is a sequence of non-blank lines that is not another block-level construct.
    /// </summary>
    ParagraphBlockStart,

    /// <summary>
    /// Represents the end of a paragraph block. Value is empty. Metadata is null.
    /// Follows the last line of the paragraph.
    /// </summary>
    ParagraphBlockEnd,

    /// <summary>
    /// Represents an indented code block. Value is empty; the content is streamed as plain Text
    /// tokens through the metadata's inline token handler. An indented code block is a sequence of
    /// non-blank lines, each preceded by four or more columns of indentation, separated by blank
    /// lines. It has no info string.
    /// </summary>
    IndentedCodeBlock
}
