---
layout: default
title: "CommonMark Compliance"
---

# CommonMark Compliance

The `ToHtml` API uses [CommonMark 0.31.2](https://spec.commonmark.org/0.31.2/) as its reference for converting Markdown to HTML. Because NTokenizers is built on a **streaming architecture** — it processes input character-by-character and emits output incrementally as it arrives — full byte-for-byte conformance with the CommonMark reference implementation is not possible in a number of cases.

This page lists all documented differences. The intended output is defined by the `NTokenizers.Tests.ToHtml` test suite; every intentional difference is annotated with a `// Deviation:` comment next to the corresponding assertion.

## Design-level deviations

These properties apply to the NTokenizers library as a whole, not only to the ToHtml output:

- **Streaming with bounded lookahead.** Tokenizers process input character-by-character and must keep emitting tokens while input arrives. Lookahead is limited to what the stream can buffer (typically 1-4 characters). A tokenizer never requires unbounded future input to decide on a token, which rules out whole-document analysis.
- **Whitespace is preserved, and every line ending appears in the token stream exactly once.** CommonMark removes or normalizes some whitespace and newlines; this library keeps them, because the token stream is also used to generate console output. The Markdown tokenizer follows a *block-separator whitespace contract*: no block parser consumes the line ending of the line it parses, the tokenizer loop that owns a line emits it as whitespace-only text right after that line's tokens; structural decoration may be consumed but a line ending never is; a line belongs to the innermost container whose markers it carries, and that owner emits its ending; and end of stream is not special, so trailing newlines are emitted like any others. Windows `\r\n` input normalizes to `\n` in the stream. This is a property of the token stream, not of the HTML: CommonMark says nothing about token streams, so the contract costs no conformance.
- **Paragraph tokens are not mandatory.** Emitting paragraph tokens is not a requirement of the tokenizer (for example, paragraph tokens are not emitted inside lists).

## ToHtml output deviations

### Rendering

- **Fenced code blocks render as a decorated container** — a `<div class="code-block-container">` with a language header and a copy-to-clipboard button — instead of a bare `<pre><code>` element. This is the most frequent difference.
- **Soft line breaks render as `<br/>`.** Inline (soft) line breaks inside a paragraph are emitted as `<br/>` instead of being folded into a single space.
- **List items wrap their content in `<p>`.** The loose/tight list item semantics differ from the spec: list item content is wrapped in a `<p>` element.

### Content fidelity

The tokenizer preserves content exactly as it appears in the input:

- **Fenced code content keeps its full line indentation.** The spec strips the common indent of the fence content; this output keeps every line exactly as written.
- **The fence info string is not unescaped and not entity-decoded.** A leading space and backslashes are kept as-is (for example ` ``` foo\+bar ` keeps the backslash in the language name).
- **Unclosed fences read to the end of the stream.** If a fenced code block is never closed, its content is read raw until the end of the input.
- **Indented closing fences are not recognized.** A closing fence line indented with spaces (`  ````) does not close the block.
- **Code spans preserve surrounding whitespace.** CommonMark trims a single leading and trailing space from a code span when both ends have spaces; this output keeps the whitespace as written.

### Typographic replacements

- **Typographic abbreviations are replaced.** `(c)`/`(C)` renders as ©, `(r)`/`(R)` as ®, `(tm)`/`(TM)` as ™, `(p)`/`(P)` as §, and `+-` as ±. The CommonMark spec renders all of these sequences as literal text.

### Raw HTML

- **Inline pass-through only.** A `<` followed by a letter, `/`, `!` or `?` starts a raw-HTML span that is emitted verbatim up to the first `>`. Tag structure is not validated, Markdown inside attribute text still parses, and newlines inside a paragraph become `<br/>`.
- **Autolink fall-through.** An angle-bracketed span that is neither a valid URI (a scheme of at least two characters plus a non-empty remainder) nor a valid email address is left as raw text.

### Entity and character references

- **Entity and character references are not decoded.** Named, decimal, and hex references (for example `&ouml;`, `&#123;`, `&#x41;`) are rendered as literal text with the `&` escaped to `&amp;`. This applies to body text, code blocks, indented code, and `href`/`title` attributes.

### Emphasis

- **Emphasis is not nested.** A delimiter run always closes at the first matching delimiter it finds, so nested constructs render flattened (for example `_(_foo_)_`, which the spec renders as `<em>(<em>foo</em>)</em>`).
- **Multi-run underscore pairing is not supported.** Runs of two or more underscores pair greedily: the first matching run closes the emphasis, and underscore runs adjacent to a word character stay literal (for example `__foo, __bar__, baz__`).

### Links

- **Newlines in link URLs are not rejected.** A URL containing a newline still produces a link.
- **Some bracketed-URL edge cases are not fully supported.** Embedded `)`, an escaped `]`, and nested parentheses in a bracketed URL are not fully handled.

### Blockquotes

- **Four leading spaces at top level are an indented code block, not a blockquote.**
- **Indented code inside quotes** can hold more or fewer lines than the spec in a few edge cases.

### Lists

- **Any ordered list marker may interrupt a paragraph.** Any start number (not only `1.`) starts a list instead of lazy-continuing the open paragraph (spec example 303).
- **A list marker line without a quote prefix ends a blockquote** and the list is parsed in the outer scope. A prefixed marker line stays inside the quote: it interrupts the quoted paragraph and opens the list within the quote's sub-document.

### Footnotes (extension)

Footnotes are not a CommonMark feature — the spec has no footnote examples, so there is no compliance impact — but the tokenizer recognizes the GFM/Pandoc-style extension (`[^id]` references and `[^id]: content` definitions) and the ToHtml converter renders it while streaming. Nothing is ever buffered: both references and definitions are written as their tokens arrive:

- **References are anchors, not resolved links.** A `[^id]` reference renders immediately as `<sup class="tok-footnote"><a href="#fn-id" id="fnref-id">[id]</a></sup>`. Resolution is left to the browser, which resolves fragment anchors at render time. A dangling reference (one whose definition never appears) still emits its anchor; it simply does not navigate.
- **Definitions render in place, as they arrive.** Each definition is a container block: its content — paragraphs, lists, inline markup, and nested constructs — is parsed as a full markdown sub-document and rendered inside `<div class="footnote" id="fn-id">…</div>` as its tokens arrive. The container is led by an identifier line (`<p class="footnote-label">`) that mirrors the reference marker and links back to the reference anchor (`#fnref-id`), so the reference/definition pairing is visible in the rendered document. The stream can go on forever, so definitions are never held back for an end-of-collection section.
- **Recognition is shape-based.** An identifier is a non-empty run of letters, digits, `-`, and `_`. A reference is recognized anywhere inline (a `]` followed by `(` makes it a link instead); a definition is recognized only at a line start (up to three columns of indentation), can interrupt an open paragraph, and its content spans continuation lines until a blank line or the next definition line. Inside a blockquote the quote markers are stripped from the definition and its content.

### Custom containers (extension)

Custom containers — `::: name` fenced divs (Markdown Extra, Obsidian callouts, MkDocs admonitions) — are not a CommonMark feature, but the tokenizer recognizes them and the ToHtml converter renders them while streaming:

- **A container is a block.** `::: name` opens a container whose content — paragraphs, lists, nested containers — is parsed as markdown until the closing `:::` line. The ToHtml converter renders `<div class="tok-container tok-container-{name}">…</div>`, closing the div when the content ends.
- **The closing fence emits nothing.** The closing `:::` line (a line that is exactly `:::` after up to three columns of indentation) closes the container opened at the same level; it renders no markup of its own. `::: ... :::` pairs nest, and an unclosed container runs to end of stream.
- **A bare `:::` never opens a container.** Only a named line opens one; a stray bare `:::` renders as literal text.
- **Built-in callout palettes.** The embedded CSS colors the named admonition groups:

  | Container names | Palette |
  |---|---|
  | `note`, `info` | blue |
  | `tip`, `hint` | green |
  | `important` | purple |
  | `warning`, `caution` | yellow |
  | `danger`, `error` | red |
  | any other name | neutral gray |

  The class name is lowercased, so `::: Note`, `::: NOTE` and `::: note` all render with the same palette.

### Image dimensions (extension)

Image dimensions written as `=WIDTHxHEIGHT` after the destination (the markdown-it-imsize notation, originating in the Maruku line) are not a CommonMark feature — CommonMark, GitHub and kramdown do not know this syntax — but the tokenizer recognizes them for inline images and the ToHtml converter renders `width`/`height` attributes:

- **A dimension suffix requires whitespace before the `=` and is anchored at the end of the destination.** URLs containing `=` (e.g. `img.png?w=100`) are never affected. Width and/or height are one or more digits; either side may be omitted (`=150x` width only, `=x150` height only), and `0` is a valid value.
- **Malformed forms are destination content.** `=x`, `=150`, `=150xabc` and `=1.5x` fall back to being part of the destination.
- **Dimensions come before the title** and work with all three title delimiters: `![alt](img.png =150x150 "title")`. Dimensions after the title are not supported.
- **Bracketed destinations keep their content verbatim.** Inside `<...>` no dimension parsing happens.
- **The token `Value` roundtrips the input**: the suffix is stripped from the destination in metadata (`Width`/`Height` on `LinkMetadata`) but kept in `Value`. Links and reference-style images are unaffected.
- **Rendering:** `![alt](img.png =150x150 "t")` produces `<img src="img.png" alt="alt" width="150" height="150" title="t" />`. Unspecified dimensions are omitted so the browser preserves the aspect ratio.

## Unsupported CommonMark features

The following CommonMark features are intentionally not supported due to the streaming architecture:

- **Link reference definitions.** `[foo]: /url "title"` definitions and their resolution to `[foo]` / `[foo][bar]` / `![foo]` references require buffering the entire document to build a lookup table, which is incompatible with streaming. Such definitions render as plain paragraphs.
- **HTML blocks** (spec block types 1-7). Block-level raw HTML requires deciding which HTML tags start a block and where it ends based on following lines; this library handles raw HTML as inline pass-through only.

## Conformance status

As of this release, **214 of the 652** [CommonMark 0.31.2 spec examples](https://spec.commonmark.org/0.31.2/) produce byte-identical output through `MarkdownConverter.ToHtml()`.

The repository contains a read-only conformance monitor, `tests/NTokenizers.Tests.ToHtml.CommonMark.Compliance`, that tracks how far the converter is from full conformance. Failing tests there are expected until the corresponding feature is implemented; the suite must never be modified, only the converter.

## See Also

- [ToHtml API](/ntokenizers/tohtml)
- [Markdown Tokenizer](/ntokenizers/markdown)
- [Home](/ntokenizers/)
