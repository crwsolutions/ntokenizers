---
layout: default
title: "Markdown"
---

# Markdown Tokenizer

The Markdown Tokenizer is designed to parse Markdown code and break it down into meaningful components (tokens) for processing. It provides stream-capable functionality for handling large Markdown files or real-time markdown processing.

## Overview

The Markdown Tokenizer is part of the NTokenizers library and provides a stream-capable approach to parsing Markdown code. It can process Markdown source code in real-time, making it suitable for large files or streaming scenarios where loading everything into memory at once is impractical.

> **Especially suitable for parsing AI chat streams**, the Markdown Tokenizer excels at processing real-time tokenized data from AI models, enabling efficient handling of streaming responses and chat conversations without buffering entire responses.

<blockquote class="warning">
 <b>Warning</b><br/><br/>
 <b>Since 10.0.0 every line ending appears in the token stream exactly once</b> as whitespace-only <code>Text</code>, right after the tokens of the line it ends. A renderer that synthesised a line break per block must drop that synthesis, or it doubles every break. See the <a href="/ntokenizers/migrating-v9-v10">v9 → v10 migration guide</a>.<br/><br/>
 The <code>MarkdownTokenizer</code> makes heavy use of inline tokenizers for features like code fences, links, tables, emojis, footnotes, and more.<br/><br/>
 To get the full functionality, you need to handle each token’s <code>Metadata</code> and process any inline tokens it contains. If you skip handling these metadata types, <b>some characters may be eaten or disappear</b>, because the inline tokenizers strip or transform markdown symbols during parsing.
</blockquote>

## Public API

The Markdown Tokenizer inherits from `BaseTokenizer<MarkdownToken>` and provides the following key methods:

- `ParseAsync(Stream stream, Func<MarkdownToken, Task> onToken)` - Asynchronously parses a stream of Markdown code
- `Parse(Stream stream, Func<MarkdownToken, Task> onToken)` - Synchronously parses a stream of Markdown code
- `Parse(string input)` - Parses a string of Markdown code and returns a list of tokens
- `ParseAsync(TextReader reader, Func<MarkdownToken, Task> onToken)` - Asynchronously parses from a TextReader

### Inline tokenizers

The `MarkdownTokenizer` produces tokens that carry **metadata** describing the type of content they represent. Tokens that contain inline (sub) tokens run that sub-tokenizer with `ParseInlinesAsync` — called and awaited from inside the handler for the container token; the call completes when the section is fully consumed:

```csharp
await listMetadata.ParseInlinesAsync(async inlineToken => { /* Handle inline tokens here */ })
```

Handling this metadata correctly is essential to render the markdown accurately. Below is a breakdown of the different metadata types, separated into **code block types** and **other markdown types**:

#### Code block metadata

The Markdown tokenizer delegates code blocks to language-specific sub-tokenizers. Each code block produces metadata that runs the language sub-tokenizer via `ParseInlinesAsync`:

```csharp
if (token.Metadata is ICodeBlockMetadata codeBlock)
{
    await codeBlock.ParseInlinesAsync(async inlineToken =>
    {
        // inlineToken.TokenType is the language-specific token type
        // inlineToken.Value is the token content
    });
}
```

**Markup languages:**
- `HtmlCodeBlockMetadata` — ```html ... ```
- `CssCodeBlockMetadata` — ```css ... ```

**Data formats:**
- `JsonCodeBlockMetadata` — ```json ... ```
- `YamlCodeBlockMetadata` — ```yaml ... ```
- `TomlCodeBlockMetadata` — ```toml ... ```
- `XmlCodeBlockMetadata` — ```xml ... ``` (also used for XAML and SVG code blocks)

**Programming languages:**
- `CSharpCodeBlockMetadata` — ```csharp ... ```
- `CCodeBlockMetadata` — ```c ... ```
- `CppCodeBlockMetadata` — ```cpp ... ```
- `GoCodeBlockMetadata` — ```go ... ```
- `JavaCodeBlockMetadata` — ```java ... ```
- `KotlinCodeBlockMetadata` — ```kotlin ... ```
- `PythonCodeBlockMetadata` — ```python ... ```
- `RustCodeBlockMetadata` — ```rust ... ```
- `SqlCodeBlockMetadata` — ```sql ... ```
- `SwiftCodeBlockMetadata` — ```swift ... ```
- `TypeScriptCodeBlockMetadata` — ```typescript ... ```

**Fallback:**
- `GenericCodeBlockMetadata` — used for any unrecognized language tag

#### Other markdown metadata
- `HeadingMetadata`
- `BlockquoteMetadata`
- `ListMetadata`
- `ListItemMetadata`
- `OrderedListItemMetadata`
- `IndentedCodeBlockMetadata`
- `TableMetadata`
- `LinkMetadata`
- `FootnoteMetadata`
- `EmojiMetadata`

# Architecture

Most **tokenizers**, such as json, xml, or etc..., can be used individually, depending on the specific format you want to parse.

The `MarkdownTokenizer` however is a special case. Instead of working on a single format, it acts as a **composite tokenizer**, using the other tokenizers as **subtokenizers**. When parsing a stream, MarkdownTokenizer delegates portions of the input to the appropriate subtokenizer, allowing it to handle multiple formats seamlessly in one pass.

The same principle applies to inline tokenizers such as Heading, Blockquote, ListItem, and others. However, they cannot be used individually and produce the same token types as the `MarkdownTokenizer`.

### Diagram

```
         ┌─────────┐
         │ stream  │
         └─────────┘
              │  ParseAsync()
              ▼
   ┌─────────────────────┐
   │  MarkdownTokenizer  │ ───────────► fire markdown tokens
   └─────────────────────┘
              │
              ▼       ┌─────────┐
              ├──────►│   json  │ ───► fire json tokens
              │       └─────────┘
              │
              │       ┌─────────┐
              ├──────►│ Heading │ ───► fire markdown tokens
              │       └─────────┘
              │
              │       ┌─────────┐
              ├──────►│   html  │ ───► fire html tokens
              │       └─────────┘
              │            │
              │            ▼       ┌─────────┐
              │            ├──────►│   css   │ ───► fire css tokens
              │            │       └─────────┘
              │            │
              │            │       ┌─────────┐
              │            └──────►│ script  │ ───► fire typescript tokens
              │                    └─────────┘
              │       ┌─────────┐
              └──────►│  etc..  │ ───► etc
                      └─────────┘
```

##### Example: Handling Inline Tokens

```csharp
// Main MarkdownTokenizer
await MarkdownTokenizer.Create().ParseAsync(stream, onToken: async token =>
{
    // Handle inline tokens for list items, do this for all the metadata types you expect
    if (token.Metadata is ListItemMetadata listMetadata)
    {
        await listMetadata.ParseInlinesAsync(async inlineToken =>
        {
            // Example: simply write the inline token value
            await ansiConsole.WriteAsync(inlineToken.Value);

        });
    }

    // You can handle other token types here...
});
```

## Usage Examples

### Basic Usage with Stream

```csharp
using NTokenizers.Markdown;
using NTokenizers.Markdown.Metadata;
using Spectre.Console;
using System.Diagnostics;
using System.Text;

string markdownCode = """
    # Heading
    
    This is **bold** and this is *italic*.
    
    - List item 1
    - List item 2
    """;

using var stream = new MemoryStream(Encoding.UTF8.GetBytes(markdownCode));
await MarkdownTokenizer.Create().ParseAsync(stream, onToken: async token =>
{
    if (token.Metadata is ListItemMetadata listMetadata)
    {
        AnsiConsole.Write(new Markup($"{token.Value}[bold lime]{listMetadata.Marker} [/]"));
        await listMetadata.ParseInlinesAsync(async inlineToken =>
        {
            var value = Markup.Escape(inlineToken.Value);
            AnsiConsole.Write(new Markup($"[bold red]{value}[/]"));
        });
        AnsiConsole.WriteLine();
        Debug.WriteLine("Written listItem inlines");

    }
    else if (token.Metadata is HeadingMetadata headingMetadata)
    {
        await headingMetadata.ParseInlinesAsync(async inlineToken =>
        {
            var value = Markup.Escape(inlineToken.Value);
            var colored = headingMetadata.Level != 1 ?
                new Markup($"[bold GreenYellow]{value}[/]") :
                new Markup($"[bold yellow]** {value} **[/]");
            AnsiConsole.Write(colored);
        });
        Debug.WriteLine("Written Heading inlines");
    }
    else
    {
        var value = Markup.Escape(token.Value);
        var colored = token.TokenType switch
        {
            MarkdownTokenType.Bold => new Markup($"[bold]{value}[/]"),
            MarkdownTokenType.Italic => new Markup($"[italic]{value}[/]"),
            MarkdownTokenType.Text => new Markup($"{value}"),
            _ => new Markup(value)
        };
        AnsiConsole.Write(colored);
    }
});
```

### Advanced Usage with Inline Code Blocks

Here's an example showing how to use the `MarkdownTokenizer` with a stream containing markdown text and JSON inline code blocks:

```csharp
await MarkdownTokenizer.Create().ParseAsync(reader, onToken: async token =>
{
    //Handle json code fence
    if (token.Metadata is JsonCodeBlockMetadata jsonMetadata)
    {
        await jsonMetadata.ParseInlinesAsync(async inlineToken =>
        {
            var value = Markup.Escape(inlineToken.Value);
            var colored = inlineToken.TokenType switch
            {
                JsonTokenType.StartObject => new Markup($"[yellow]{value}[/]"),
                JsonTokenType.EndObject => new Markup($"[yellow]{value}[/]"),
                JsonTokenType.StartArray => new Markup($"[yellow]{value}[/]"),
                JsonTokenType.EndArray => new Markup($"[yellow]{value}[/]"),
                JsonTokenType.PropertyName => new Markup($"[cyan]{value}[/]"),
                JsonTokenType.StringValue => new Markup($"[green]{value}[/]"),
                JsonTokenType.Number => new Markup($"[magenta]{value}[/]"),
                JsonTokenType.True => new Markup($"[orange1]{value}[/]"),
                JsonTokenType.False => new Markup($"[orange1]{value}[/]"),
                JsonTokenType.Null => new Markup($"[grey]{value}[/]"),
                JsonTokenType.Colon => new Markup($"[yellow]{value}[/]"),
                JsonTokenType.Comma => new Markup($"[yellow]{value}[/]"),
                JsonTokenType.Whitespace => new Markup($"[grey]{value}[/]"),
                _ => new Markup(value)
            };
            AnsiConsole.Write(colored);
        });
    }
    else
    {
        // Handle regular markdown tokens
        var value = Markup.Escape(token.Value);
        var colored = token.TokenType switch
        {
            MarkdownTokenType.Text => new Markup($"{value}"),
            MarkdownTokenType.Bold => new Markup($"[bold]{value}[/]"),
            MarkdownTokenType.Italic => new Markup($"[italic]{value}[/]"),
            _ => new Markup(value)
        };

        AnsiConsole.Write(colored);
    }

    if (token.Metadata is InlineMarkdownMetadata)
    {
        AnsiConsole.WriteLine();
    }
});
```

### Using with TextReader

```csharp
using NTokenizers.Markdown;
using System.IO;

string markdownCode = "This is **bold** text.";
using var reader = new StringReader(markdownCode);
await MarkdownTokenizer.Create().ParseAsync(reader, onToken: async token =>
{
    Console.WriteLine($"Token: {token.TokenType} = '{token.Value}'");
});
```

### Parsing String Directly

```csharp
using NTokenizers.Markdown;

string markdownCode = "# Title\n\nSome *text* here.";
var tokens = MarkdownTokenizer.Create().Parse(markdownCode);
foreach (var token in tokens)
{
    Console.WriteLine($"Token: {token.TokenType} = '{token.Value}'");
}
```

### Use Processed stream as string

```csharp
using NTokenizers.Markdown;
using System.IO;
using System.Text;

string markdownCode = "This is **bold** and *italic*.";
using var stream = new MemoryStream(Encoding.UTF8.GetBytes(markdownCode));
var processed = new StringBuilder();

await MarkdownTokenizer.Create().ParseAsync(stream, token =>
{
    processed.Append(token.TokenType switch
    {
        MarkdownTokenType.Bold => $"<b>{token.Value}</b>",
        MarkdownTokenType.Italic => $"<i>{token.Value}</i>",
        MarkdownTokenType.Heading => $"<h1>{token.Value}</h1>",
        MarkdownTokenType.Link => $"<a>{token.Value}</a>",
        _ => token.Value
    });
    return Task.CompletedTask;
});

Console.WriteLine(processed.ToString());
```

## Token Types

The Markdown Tokenizer produces tokens of type `MarkdownTokenType` with the following token types:

- `Text` - Represents plain text content
- `Bold` - Represents bold text (value contains text without `**` markers)
- `Italic` - Represents italic text (value contains text without `*` markers)
- `BoldItalic` - Represents bold italic text (value contains text without `***` or `___` markers)
- `Heading` - Represents a heading (value contains text without `#` markers, level in Metadata)
- `HorizontalRule` - Represents a horizontal rule (`---` or `***`)
- `TypographicReplacement` - Represents a typographic replacement (value contains the replacement character: `(c)`/`(C)` → ©, `(r)`/`(R)` → ®, `(tm)`/`(TM)` → ™, `(p)`/`(P)` → §, `+-` → ±)
- `Blockquote` - Represents a blockquote (value is empty; the content is streamed as tokens through the metadata's inline token handler, a full markdown sub-document including nested blockquotes)
- `UnorderedListItem` - Represents an unordered list item (value contains the item text without `+`, `-`, `*` markers)
- `OrderedListItem` - Represents an ordered list item (value contains the item text without number prefix, item number in Metadata)
- `ListStart` - Represents the start of a list (value is empty; `ListMetadata` carries the list kind)
- `ListEnd` - Represents the end of a list (value is empty; `ListMetadata` carries the list kind matching the corresponding `ListStart`)
- `CodeInline` - Represents inline code (value contains code without `` ` `` markers)
- `CodeBlock` - Represents a code block (value contains code without ``` markers, language in Metadata)
- `Table` - Represents a table (value is empty, structure in Metadata)
- `TableRow` - Represents a table row (value is empty, position in Metadata)
- `TableCell` - Represents a table cell (value contains cell content without `|` delimiters)
- `TableAlignments` - Represents table column alignments (value is empty, alignments in Metadata)
- `Link` - Represents a link (value contains link text without `[ ]` markers, URL in Metadata)
- `Image` - Represents an image (value contains alt text without `![ ]` markers, URL and title in Metadata, optional `=WxH` dimensions as `Width`/`Height`)
- `Emoji` - Represents an emoji (value contains emoji name without `:` markers)
- `Subscript` - Represents subscript text (value contains content without `^` markers)
- `Superscript` - Represents superscript text (value contains content without `~` markers)
- `InsertedText` - Represents inserted text (value contains content without `++` markers)
- `MarkedText` - Represents marked text (value contains content without `==` markers)
- `FootnoteReference` - Represents a footnote reference (value contains reference ID without `[^ ]` markers)
- `FootnoteDefinition` - Represents a footnote definition (value is empty; the content is a markdown sub-document streamed through `FootnoteDefinitionMetadata`)
- `CustomContainer` - Represents a custom container opened by a `::: name` line (value contains the container name without `:::` markers; the content is streamed as tokens through the metadata's inline token handler, a full markdown sub-document including nested containers, stopping at the closing `:::` line)
- `HtmlTag` - Represents an HTML tag (value contains complete tag including `< >` markers)
- `ParagraphBlockStart` - Represents the start of a paragraph block (value is empty; a sequence of non-blank lines that is not another block-level construct)
- `ParagraphBlockEnd` - Represents the end of a paragraph block (value is empty; follows the last line of the paragraph)
- `IndentedCodeBlock` - Represents an indented code block (value is empty; content is streamed as plain `Text` tokens through the metadata's inline token handler; four or more columns of indentation, no info string)

More info: [MarkdownTokenType.cs](https://github.com/crwsolutions/ntokenizers/blob/main/src/NTokenizers/Languages/Markdown/MarkdownTokenType.cs)

## Supported Code Block Languages

The Markdown Tokenizer supports code blocks for many languages. Code blocks using `xml`, `xaml`, or `svg` language identifiers all use the same XML tokenizer, since XAML and SVG are XML-based formats.

## See Also

- [ToHtml API](/ntokenizers/tohtml)
- [Json Tokenizer](/ntokenizers/json)
- [Home](/ntokenizers/)
