---
layout: default
title: "Migrating from v9 to v10"
---

# Migrating from v9 to v10

Version 10.0.0 is a **breaking** release. The headline change is not an API rename but a contract: **the Markdown token stream now preserves every line ending of your input.** On top of that, the capture API split (plain methods no longer return the consumed source; `...AndReturnSource` variants do), four `MarkdownTokenType` members that v9 never emitted are gone, and the Markdown parser changed behaviour in a handful of places that are easy to miss.

```text
input:  "# Title\n"

9.x  →  Heading("Title")            the tokenizer ate the line ending
10.0 →  Heading("Title") Text("\n") the line ending is part of the stream
```

## Summary of breaking changes

| 9.x | 10.0 | Where |
|-----|------|-------|
| The tokenizer consumes line endings after line-start constructs, at end of stream, and inside list items, blockquotes, custom containers and footnote definitions | Every line ending appears in the stream exactly once, as whitespace-only `Text`, right after the tokens of the line it ends | `MarkdownTokenizer` and every container metadata |
| `MarkdownTokenType.Emphasis` | removed — never emitted; single-delimiter emphasis is `Italic` | `MarkdownTokenType` |
| `MarkdownTokenType.DefinitionTerm`, `DefinitionDescription`, `Abbreviation` | removed — never emitted; definition lists and abbreviations are not CommonMark or GFM | `MarkdownTokenType` |
| Underscore runs adjacent to a word character pair as emphasis | stay literal | inline Markdown parsing |
| A list inside a blockquote is split into one `Blockquote` token per source line; a nested list inside a quoted item does not nest | the quoted list is one `ListStart` / items / `ListEnd` sequence, and nested lists nest | `BlockquoteMetadata` |
| A table inside a blockquote produces one `Table` token per quoted line plus a degenerate row-less token | a single `Table` token spanning all quoted rows | `TableMarkdownTokenizer` |
| An unresolved reference-style image (`![alt][ref]`) mangles into a partial fragment | passes through verbatim as `Text` | image parsing |
| `Parse`/`ParseAsync`/`WriteHtml*` entry points return the consumed source as `string`/`Task<string>`, recording every character whether or not you read it | the existing names return `Task`/`void` and record nothing; new `...AndReturnSource` variants record and return the source | tokenizer entry points and `MarkdownConverter` (section 5) |
| `BaseSubTokenizer.ParseAsync(TextReader, StringBuilder, ...)` overloads and a `capture` (`StringBuilder`) constructor parameter on the metadata classes | removed — the pipeline records input through an internal proxy installed at the entry points | `BaseSubTokenizer`, metadata classes (section 5) |

## Upgrade checklist

Work through this top to bottom; each section below gives the details.

- [ ] Bump the `NTokenizers` package reference to **10.0.0**
- [ ] Delete every `case`/switch branch on `Emphasis`, `DefinitionTerm`, `DefinitionDescription` and `Abbreviation` (the compiler finds them all)
- [ ] **Remove the line breaks your renderer synthesises per block** — this is the change that affects console and UI renderers
- [ ] Decide how your renderer treats whitespace-only `Text` between block tokens (see [section 2](#2-the-block-separator-whitespace-contract))
- [ ] Add cases for the token types the Markdown tokenizer now emits but v9 never did (`TypographicReplacement`, `FootnoteReference`, `FootnoteDefinition`, `CustomContainer`)
- [ ] Re-run your Markdown fixtures: quoting, lists, tables and emphasis all changed behaviour
- [ ] Check CRLF input: the stream normalises `\r\n` to `\n`
- [ ] For every call that keeps the returned source string: rename it to the `...AndReturnSource` variant; for every call that ignores it: drop the assignment (the compiler finds them all — see [section 5](#5-the-capture-api-split))

## 1. Removed token types

`Emphasis`, `DefinitionTerm`, `DefinitionDescription` and `Abbreviation` were declared but **never emitted** by any version of the tokenizer. Removing them is a compile-time break only — no runtime behaviour changes.

- Single-delimiter emphasis was always `MarkdownTokenType.Italic`; `Bold` and `BoldItalic` are unchanged.
- Definition lists and abbreviations are not part of CommonMark or GFM, so no replacement exists. The HTML `abbr` mechanism remains available through the raw-HTML inline pass-through.

<blockquote class="warning">
  <b>Note</b><br/><br/>
  A <code>switch</code> on <code>MarkdownTokenType</code> that had no <code>default</code> branch and relied on these members simply loses four dead cases. Search for the names rather than reasoning about reachability.
</blockquote>

## 2. The block-separator whitespace contract

In v9 the Markdown tokenizer consumed line endings in several places: after a line-start construct (`#`, `>`, `-`, `1.`, a fence, a table row), at end of stream, and inside list items, blockquotes, custom containers and footnote definitions. A renderer therefore had to *synthesise* a line break for every block it closed — and got it wrong wherever the tokenizer had eaten one.

In v10 no block parser consumes the line ending of the line it parses. The tokenizer instance that owns a line emits it as whitespace-only `Text` immediately after that line's tokens:

```text
input:  "# Title\n\nFirst paragraph\n"

9.x  →  Heading("Title") ParagraphBlockStart Text("First") Text(" ") Text("paragraph") ParagraphBlockEnd

10.0 →  Heading("Title") Text("\n") Text("\n")
        ParagraphBlockStart Text("First") Text(" ") Text("paragraph") ParagraphBlockEnd Text("\n")
```

The rules the stream follows:

- **No parser consumes a line ending.** Only the main loop of the tokenizer that owns the line emits it.
- **Decoration is consumable; a line ending never is.** Quote markers, list markers, `#`, fences, pipes and indent offsets may be consumed without tokens.
- **Line ownership decides emission.** Every line belongs to the innermost container whose markers it carries, and that owner emits its ending. A container boundary never eats, drops or redirects one.
- **Sections keep their internal line endings; a block ends with content, not with a newline.** Paragraph soft breaks stay inside the paragraph region, and fenced and indented code keep their content line endings inside content tokens. The line ending that ends a block's *last* line is separation, never section content. The one exception is the table row grid, which is structure: `TableRow` tokens delimit rows and the newlines between rows stay dropped.
- **End of stream is not special.** A document's trailing newlines are emitted like any others; trimming them for layout is a renderer decision.
- **CRLF normalises to `\n`** in the stream.

### What this means for your renderer

**A renderer that writes token values verbatim now produces the input's line structure for free**, with no block-specific code:

```csharp
await markdown.ParseAsync(stream, async token =>
{
    // no "write a newline after each block" bookkeeping any more
    await writer.WriteAsync(Escape(token.Value));
});
```

**A renderer that synthesised a line break per block must delete that synthesis**, or it doubles every break. The break now arrives as a `Text` token whose value is whitespace-only:

```csharp
// 9.x — you needed this bookkeeping
if (previousWasBlock) await writer.WriteAsync(Environment.NewLine);

// 10.0 — the stream already says where the blocks end
```

<blockquote class="warning">
  <b>Warning</b><br/><br/>
  <b>Whitespace-only <code>Text</code> between block tokens is block separation, not content.</b> Render it as layout (a line break, a margin, a spacer) and never as text inside the block before or after it. Inside a paragraph, newline <code>Text</code> is still a soft line break and is unaffected.
</blockquote>

<blockquote class="warning">
  <b>Note</b><br/><br/>
  The <a href="/ntokenizers/tohtml">ToHtml</a> converter keeps its own line-break policy and its HTML output is essentially unchanged: it renders separation as a line break and adds the breaks its tags need. The one visible difference is that an indented code block's content no longer ends with the input's last line ending — the <code>&lt;pre&gt;</code> element now ends on a line break, as the CommonMark reference output does.
</blockquote>

## 3. Markdown parsing behaviour changes

These are not API breaks, but they change the tokens you receive for the same input:

- **Intra-word underscores stay literal.** A run of underscores adjacent to a word character is text, not a delimiter (`snake_case_name` is no longer split into emphasis).
- **Quoted lists are one list.** A list inside a blockquote is parsed as a list, not as one `Blockquote` token per source line, and a list nested inside a quoted item nests correctly.
- **Quoted tables are one table.** A table inside a blockquote (and inside nested blockquotes) is a single `Table` token spanning all quoted rows.
- **Unresolved reference-style images pass through.** `![alt][ref]`, `![alt][]` and the shortcut `![alt]` no longer mangle into a partial fragment; the raw source is emitted as `Text`.

## 4. Token types the tokenizer now emits

These `MarkdownTokenType` members existed in v9 but nothing emitted them. A `switch` without a `default` branch now receives token types it has never seen:

- **`TypographicReplacement`** — `(c)`, `(r)`, `(tm)`, `(p)` and `+-` produce the replacement character. Code spans and code blocks keep their text.
- **`FootnoteReference`** and **`FootnoteDefinition`** — `[^id]` references and `[^id]: content` definitions. A definition is a container block whose content is a markdown sub-document.
- **`CustomContainer`** — a `::: name` line opens a container block whose content is parsed as markdown until the closing `:::` line.
- **`Emoji`** — unchanged as a token, but the ToHtml converter now renders a resolved shortcode as the actual emoji character.

<blockquote class="warning">
  <b>Warning</b><br/><br/>
  Handle the metadata of every container token you emit. <code>HeadingMetadata</code>, <code>BlockquoteMetadata</code>, <code>ListItemMetadata</code>, <code>TableMetadata</code>, <code>FootnoteDefinitionMetadata</code>, <code>CustomContainerMetadata</code> and every <code>CodeBlockMetadata&lt;T&gt;</code> carry a sub-parsed section you must consume with <code>await metadata.ParseInlinesAsync(handler)</code>. Skipping it makes characters disappear, because the inline tokenizer strips or transforms the markdown symbols while parsing.
</blockquote>

## 5. The capture API split

Every entry point that could hand back the consumed source — the `Write*` methods of the ToHtml API and the `Parse`/`ParseAsync` stream overloads of every tokenizer — used to return the input as a `string`/`Task<string>`, recording every character through a capture buffer whether or not the caller read it. Streaming callers (a Kestrel response body, an AI chat stream) paid for a full second copy of the document they never looked at.

The entry points are now split in two: the **existing name** is a plain `Task`/`void` method that records nothing, and a new **`...AndReturnSource`** variant records the input and returns it.

| 9.x | 10.0 |
|-----|------|
| `Task<string> WriteHtmlAsync(Stream/TextReader, TextWriter, ct)` | `Task WriteHtmlAsync(...)` + `Task<string> WriteHtmlAndReturnSourceAsync(...)` |
| `Task<string> WriteHtmlDocumentAsync(Stream/TextReader, TextWriter, ct)` | `Task WriteHtmlDocumentAsync(...)` + `Task<string> WriteHtmlDocumentAndReturnSourceAsync(...)` |
| `Task<string> ParseAsync(Stream..., onToken)` (4 overloads) | `Task ParseAsync(...)` + `Task<string> ParseAndReturnSourceAsync(...)` |
| `string Parse(Stream..., onToken)` (4 overloads) | `void Parse(...)` + `string ParseAndReturnSource(...)` |
| `Task<string> ParseAsync(TextReader, stopDelimiter?, onToken)` (2 overloads, sub-tokenizers) | `Task ParseAsync(...)` + `Task<string> ParseAndReturnSourceAsync(...)` |

The migration rule is one line: **keep the returned string? Add `AndReturnSource` to the call. Don't? Drop the assignment.**

```csharp
// 9.x — captured the source whether you read it or not
string markdown = await MarkdownConverter.WriteHtmlAsync(stream, writer);

// 10.0 — you need the source
string markdown = await MarkdownConverter.WriteHtmlAndReturnSourceAsync(stream, writer);

// 10.0 — you don't: no capture, no second copy of the document
await MarkdownConverter.WriteHtmlAsync(stream, writer);
```

The HTML-returning family (`ToHtml`, `ToHtmlAsync`, `ToHtmlDocument*`, `GetCss()`) is untouched: it returns the **HTML**, never the source.

### Removed capture plumbing

The capture mechanism itself lost its public surface in the same release:

- the `BaseSubTokenizer.ParseAsync(TextReader, StringBuilder, string?, ...)` overloads are removed — no caller needs to pass its own capture buffer;
- the `capture` (`StringBuilder`) constructor parameter is removed from `InlineMetadata`, `CodeBlockMetadata`, every language `*CodeBlockMetadata` and every Markdown metadata class. If you constructed one of these directly (unusual — the tokenizers create them), drop the capture argument: the constructors now take `(language, )reader, lookahead[, stopDelimiter]`.

Input recording now lives in one internal proxy (`ProxyReader`) installed once per public entry point; readers downstream may strip, discard or replay characters, but the record stays faithful to the raw input.

## What did NOT change

- The streaming model: per-character processing, bounded lookahead, one token at a time, and the `Func<TToken, Task>` handler contract from v9
The HTML-returning ToHtml API (`ToHtml`, `ToHtmlAsync`, `ToHtmlDocument*`, `GetCss()`) — the `Write*` methods changed shape (section 5), but what they write did not
- Token values, metadata properties and the token types of every **non-Markdown** format — those streams are unchanged
- Fence language aliases (`csharp` / `cs` / `c#`, `xml` / `xaml` / `svg`, …)
- `Parse(string)` and the other in-memory conveniences

## See also

- [Migrating from v8 to v9](/ntokenizers/migrating-v8-v9) — the async token handler change
- [CommonMark compliance](/ntokenizers/commonmark) — every documented difference from the spec
- [Markdown tokenizer](/ntokenizers/markdown)