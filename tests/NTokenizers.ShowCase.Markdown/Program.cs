using System.Diagnostics;
using System.IO.Pipes;
using System.Text;
using NTokenizers.C;
using NTokenizers.Core;
using NTokenizers.Cpp;
using NTokenizers.Css;
using NTokenizers.Go;
using NTokenizers.Html;
using NTokenizers.Java;
using NTokenizers.Json;
using NTokenizers.Kotlin;
using NTokenizers.Markdown;
using NTokenizers.Markdown.Metadata;
using NTokenizers.Python;
using NTokenizers.Rust;
using NTokenizers.Swift;
using NTokenizers.Toml;
using NTokenizers.Typescript;
using NTokenizers.Xml;
using Spectre.Console;
using Spectre.Console.Rendering;

class Program
{
    private static int _trailingLineBreaks;
    private static StringBuilder? _livePanelMarkup;
    private static LiveDisplayContext? _livePanelContext;

    static async Task Main()
    {
        string markdown = """
        - Item 1
          * Nested item
        - Item 2

        > ## Css example
        > ```css
        > .user {
        >     color: #FFFFFF;
        >     active: true;
        > }
        > ```

        Here is some **bold** text and some *italic* text.

        Star: \* and Underscore: \_

        Here is some larger text: Lorem ipsum dolor sit amet, consectetur adipiscing elit. Sed do eiusmod tempor incididunt ut labore et dolore magna aliqua. Ut enim ad minim veniam, quis nostrud exercitation ullamco laboris nisi ut aliquip ex ea commodo consequat. Duis aute irure dolor in reprehenderit in voluptate velit esse cillum dolore eu fugiat nulla pariatur. Excepteur sint occaecat cupidatat non proident, sunt in culpa qui officia deserunt mollit anim id est laborum.

        # NTokenizers Showcase

        ## XML example
        ```xml
        <user id="4821" active="true">
            <name>Laura Smith</name>
        </user>
        ```

        ## XAML example
        ```xaml
        <Window xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                Title="My App" Height="450" Width="800">
            <Button Content="Click me" />
        </Window>
        ```
        
        ## SVG example
        ```svg
        <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 100 100">
            <circle cx="50" cy="50" r="40" fill="red" />
        </svg>
        ```

        ## HTML example
        ```html
        <html>
        <head>
            <style>
                body { font-family: Arial, sans-serif; background-color: #f0f8ff; }
                .header { color: #4682b4; text-align: center; }
                .content { margin: 20px; padding: 15px; background-color: white; border-radius: 5px; }
            </style>
        </head>
        <body>
            <p>Hello world!</p>
            <script>
                console.log("Hello from the sample script!");
                document.addEventListener('DOMContentLoaded', function() {
                    console.log("DOM is fully loaded");
                });
            </script>
        </body>
        </html>
        ```

        ## JSON example
        ```json
        {
            "name": "Laura Smith",
            "active": true
        }
        ```

        ## TypeScript example
        ```typescript
        const user = {
            name: "Laura Smith",
            active: true
        };
        ```

        ## TOML example
        ```toml
        title = "My App"
        active = true
        count = 42
        ```

        ## C example
        ```c
        int main(void) {
            printf("Hello, World!\n");
            return 0;
        }
        ```

        ## C++ example
        ```cpp
        std::vector<int> numbers = {1, 2, 3};
        for (const auto& n : numbers)
            std::cout << n << std::endl;
        ```

        ## Rust example
        ```rust
        let numbers = vec![1, 2, 3];
        for n in &numbers {
            println!("{}", n);
        }
        ```

        ## Kotlin example
        ```kotlin
        val numbers = listOf(1, 2, 3)
        numbers.forEach { println(it) }
        ```

        ## Go example
        ```go
        numbers := []int{1, 2, 3}
        for _, n := range numbers {
            fmt.Println(n)
        }
        ```

        ## Swift example
        ```swift
        let numbers = [1, 2, 3]
        for n in numbers {
            print(n)
        }
        ```

        ## Java example
        ```java
        List<Integer> numbers = List.of(1, 2, 3);
        numbers.forEach(System.out::println);
        ```

        ## Python example
        ```python
        def greet(name: str) -> str:
            return f"Hello, {name}!"

        # Usage
        message = greet("World")
        ```

        ## Table example

        | Language | Paradigm | Run command   |
        | -------- | -------- | ------------- |
        | C#       | OOP      | dotnet run    |
        | Python   | Multi    | python app.py |
        | Rust     | Generic  | cargo run     |

        > A table inside a blockquote:
        >
        > | Feature          | Status |
        > | ---------------- | ------ |
        > | Streaming parser | done   |
        > | Quoted tables    | done   |

        > > A table inside a nested quote:
        > >
        > > | A | B |
        > > |---|---|
        > > | 1 | 2 |

        ## Footnote example
        Footnotes carry **bold** and `code` content.

        [^note]: A footnote with **bold**, `code` and a [link](https://example.com).
            - first item
            - second item
        """;

        // Create connected streams
        using var pipe = new AnonymousPipeServerStream(PipeDirection.Out);
        using var reader = new AnonymousPipeClientStream(PipeDirection.In, pipe.ClientSafePipeHandle);

        // Start slow writer
        var writerTask = EmitSlowlyAsync(markdown, pipe);

        async Task RenderTokenAsync(MarkdownToken token, int listDepth = 0)
        {
            if (token.Metadata is ICodeBlockMetadata codeBlock)
            {
                WriteOutputLineBreak();
                var markupText = $"[bold lime]{codeBlock.Language}:[/]";
                WriteOutput(new Markup(markupText), $"{codeBlock.Language}:", markupText);
                WriteOutputLineBreak();
            }

            if (token.Metadata is FootnoteDefinitionMetadata footnoteDefMetadata)
            {
                // A footnote definition is a container block: its content is a full
                // markdown sub-document (paragraphs, lists, inline markup), rendered here
                // like any other container's content.
                WriteOutputLineBreak();
                // Separator line above the definition, mirroring the CSS rule above
                // .footnote in the HTML output.
                var separator = new string('\u2500', 60);
                WriteOutput(new Markup($"[grey]{separator}[/]\n"), separator + "\n");
                // The "[^id]: " prefix is literal text: escape it so Spectre does not read
                // "[^id]" as a style tag (and the stray "]" as an unescaped token). The
                // trailing space keeps the marker from butting into the content: the
                // tokenizer consumes the source space after the colon as decoration.
                var fnIdText = $"[^{footnoteDefMetadata.Id}]: ";
                var fnMarkupText = $"[bold lime]{Markup.Escape(fnIdText)}[/]";
                WriteOutput(new Markup(fnMarkupText), fnIdText, fnMarkupText);
                await footnoteDefMetadata.ParseInlinesAsync(async inlineToken =>
                {
                    await RenderTokenAsync(inlineToken, listDepth);
                });
            }
            else if (token.Metadata is ListItemMetadata listMetadata)
            {
                WriteOutput(new string(' ', listDepth * 2));
                var markupText = $"{Markup.Escape(token.Value)}[bold lime]{listMetadata.Marker} [/ ]".Replace("[/ ]", "[/]");
                WriteOutput(new Markup(markupText), $"{token.Value}{listMetadata.Marker} ", markupText);
                await listMetadata.ParseInlinesAsync(async inlineToken =>
                {
                    await RenderTokenAsync(inlineToken, listDepth + 1);
                });
                Debug.WriteLine("Written listItem inlines");

            }
            else if (token.Metadata is BlockquoteMetadata blockquoteMetadata)
            {
                if (_livePanelMarkup is not null)
                {
                    // Nested quote inside an already-open panel: render the inlines into the
                    // existing panel. No new panel is started, no panel is closed here (the
                    // outermost quote's inline-parse completion owns that).
                    WriteOutputLineBreak();
                    WriteOutput(new Markup("[grey]> [/]"), "> ", "[grey]> [/]");
                    await blockquoteMetadata.ParseInlinesAsync(async inlineToken =>
                    {
                        await RenderTokenAsync(inlineToken, listDepth);
                    });
                }
                else
                {
                    if (listDepth == 0)
                    {
                        WriteOutputBlankLine();
                    }
                    else
                    {
                        WriteOutputLineBreak();
                    }

                    await AnsiConsole.Live(CreateQuotePanel(string.Empty)).StartAsync(async context =>
                    {
                        _livePanelMarkup = new StringBuilder();
                        _livePanelContext = context;

                        // The inline parse completes after all of the quote's inlines have
                        // been drained. That is the right moment to tear down the panel: it
                        // spans the entire quote, not just the first inline.
                        await blockquoteMetadata.ParseInlinesAsync(async inlineToken =>
                        {
                            await RenderTokenAsync(inlineToken, listDepth);
                        });

                        _livePanelMarkup = null;
                        _livePanelContext = null;
                    });
                }
            }
            else if (token.Metadata is HeadingMetadata headingMetadata)
            {
                await headingMetadata.ParseInlinesAsync(async inlineToken =>
                {
                    var value = Markup.Escape(inlineToken.Value);
                    var markupText = headingMetadata.Level != 1 ?
                        $"[bold GreenYellow]{value}[/]" :
                        $"[bold yellow]** {value} **[/]";
                    WriteOutput(new Markup(markupText), inlineToken.Value, markupText);
                });
                Debug.WriteLine("Written Heading inlines");
            }
            else if (token.Metadata is XmlCodeBlockMetadata xmlMetadata)
            {
                await xmlMetadata.ParseInlinesAsync(async inlineToken =>
                {
                    var value = Markup.Escape(inlineToken.Value);
                    var colored = inlineToken.TokenType switch
                    {
                        XmlTokenType.ElementName => new Markup($"[blue]{value}[/]"),
                        XmlTokenType.OpeningAngleBracket => new Markup($"[yellow]{value}[/]"),
                        XmlTokenType.ClosingAngleBracket => new Markup($"[yellow]{value}[/]"),
                        XmlTokenType.SelfClosingSlash => new Markup($"[yellow]{value}[/]"),
                        XmlTokenType.AttributeName => new Markup($"[cyan]{value}[/]"),
                        XmlTokenType.AttributeEquals => new Markup($"[yellow]{value}[/]"),
                        XmlTokenType.AttributeQuote => new Markup($"[grey]{value}[/]"),
                        XmlTokenType.AttributeValue => new Markup($"[green]{value}[/]"),
                        XmlTokenType.Text => new Markup($"[white]{value}[/]"),
                        XmlTokenType.Whitespace => new Markup($"[grey]{value}[/]"),
                        _ => new Markup(value)
                    };
                    WriteOutput(colored, inlineToken.Value);
                });
            }
            else if (token.Metadata is JsonCodeBlockMetadata jsonMetadata)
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
                    WriteOutput(colored, inlineToken.Value);
                });
            }
            else if (token.Metadata is HtmlCodeBlockMetadata htmlMetadata)
            {
                await htmlMetadata.ParseInlinesAsync(async inlineToken =>
                {
                    if (inlineToken.Metadata is TypeScriptCodeBlockMetadata tsMeta)
                    {
                        await HandleScript(tsMeta);
                    }
                    else if (inlineToken.Metadata is CssCodeBlockMetadata cssMeta)
                    {
                        await HandleCss(cssMeta);
                    }
                    else
                    {
                    var value = Markup.Escape(inlineToken.Value);
                    var colored = inlineToken.TokenType switch
                    {
                        HtmlTokenType.OpeningAngleBracket => new Markup($"[yellow]{value}[/]"),
                        HtmlTokenType.ClosingAngleBracket => new Markup($"[yellow]{value}[/]"),
                        HtmlTokenType.SelfClosingSlash => new Markup($"[yellow]{value}[/]"),
                        HtmlTokenType.AttributeName => new Markup($"[cyan]{value}[/]"),
                        HtmlTokenType.AttributeEquals => new Markup($"[yellow]{value}[/]"),
                        HtmlTokenType.AttributeQuote => new Markup($"[grey]{value}[/]"),
                        HtmlTokenType.AttributeValue => new Markup($"[green]{value}[/]"),
                        HtmlTokenType.Text => new Markup($"[white]{value}[/]"),
                        HtmlTokenType.Comment => new Markup($"[grey]{value}[/]"),
                        HtmlTokenType.Whitespace => new Markup($"[grey]{value}[/]"),
                        _ => new Markup(value)
                    };
                    WriteOutput(colored, inlineToken.Value);
                    }
                });
            }
            else if (token.Metadata is TypeScriptCodeBlockMetadata tsMetadata)
            {
                await HandleScript(tsMetadata);
            }
            else if (token.Metadata is CssCodeBlockMetadata cssMetadata)
            {
                await HandleCss(cssMetadata);
            }
            else if (token.Metadata is TomlCodeBlockMetadata tomlMetadata)
            {
                await tomlMetadata.ParseInlinesAsync(async inlineToken =>
                {
                    var value = Markup.Escape(inlineToken.Value);
                    var colored = inlineToken.TokenType switch
                    {
                        TomlTokenType.Identifier => new Markup($"[cyan]{value}[/]"),
                        TomlTokenType.StringValue => new Markup($"[green]{value}[/]"),
                        TomlTokenType.StringQuote => new Markup($"[green]{value}[/]"),
                        TomlTokenType.Number => new Markup($"[magenta]{value}[/]"),
                        TomlTokenType.Boolean => new Markup($"[orange1]{value}[/]"),
                        TomlTokenType.DateTime => new Markup($"[blue]{value}[/]"),
                        TomlTokenType.Comment => new Markup($"[dim]{value}[/]"),
                        TomlTokenType.OpenBracket or TomlTokenType.CloseBracket => new Markup($"[yellow]{value}[/]"),
                        TomlTokenType.OpenBrace or TomlTokenType.CloseBrace => new Markup($"[yellow]{value}[/]"),
                        TomlTokenType.Equal => new Markup($"[grey]{value}[/]"),
                        TomlTokenType.Comma => new Markup($"[grey]{value}[/]"),
                        TomlTokenType.Dot => new Markup($"[grey]{value}[/]"),
                        TomlTokenType.Whitespace => new Markup($"[dim]{value}[/]"),
                        _ => new Markup(value)
                    };
                    WriteOutput(colored, inlineToken.Value);
                });
            }
            else if (token.Metadata is CCodeBlockMetadata cMetadata)
            {
                await cMetadata.ParseInlinesAsync(async inlineToken =>
                {
                    var value = Markup.Escape(inlineToken.Value);
                    var colored = inlineToken.TokenType switch
                    {
                        CTokenType.Keyword => new Markup($"[blue]{value}[/]"),
                        CTokenType.Identifier => new Markup($"[cyan]{value}[/]"),
                        CTokenType.StringValue => new Markup($"[green]{value}[/]"),
                        CTokenType.Number => new Markup($"[magenta]{value}[/]"),
                        CTokenType.Operator => new Markup($"[yellow]{value}[/]"),
                        CTokenType.Comment => new Markup($"[grey]{value}[/]"),
                        CTokenType.Whitespace => new Markup($"[grey]{value}[/]"),
                        _ => new Markup(value)
                    };
                    WriteOutput(colored, inlineToken.Value);
                });
            }
            else if (token.Metadata is CppCodeBlockMetadata cppMetadata)
            {
                await cppMetadata.ParseInlinesAsync(async inlineToken =>
                {
                    var value = Markup.Escape(inlineToken.Value);
                    var colored = inlineToken.TokenType switch
                    {
                        CppTokenType.Keyword => new Markup($"[blue]{value}[/]"),
                        CppTokenType.Identifier => new Markup($"[cyan]{value}[/]"),
                        CppTokenType.StringValue => new Markup($"[green]{value}[/]"),
                        CppTokenType.Number => new Markup($"[magenta]{value}[/]"),
                        CppTokenType.Operator => new Markup($"[yellow]{value}[/]"),
                        CppTokenType.Comment => new Markup($"[grey]{value}[/]"),
                        CppTokenType.Whitespace => new Markup($"[grey]{value}[/]"),
                        _ => new Markup(value)
                    };
                    WriteOutput(colored, inlineToken.Value);
                });
            }
            else if (token.Metadata is RustCodeBlockMetadata rustMetadata)
            {
                await rustMetadata.ParseInlinesAsync(async inlineToken =>
                {
                    var value = Markup.Escape(inlineToken.Value);
                    var colored = inlineToken.TokenType switch
                    {
                        RustTokenType.Keyword => new Markup($"[blue]{value}[/]"),
                        RustTokenType.Identifier => new Markup($"[cyan]{value}[/]"),
                        RustTokenType.StringValue => new Markup($"[green]{value}[/]"),
                        RustTokenType.Number => new Markup($"[magenta]{value}[/]"),
                        RustTokenType.Operator => new Markup($"[yellow]{value}[/]"),
                        RustTokenType.Comment => new Markup($"[grey]{value}[/]"),
                        RustTokenType.Whitespace => new Markup($"[grey]{value}[/]"),
                        _ => new Markup(value)
                    };
                    WriteOutput(colored, inlineToken.Value);
                });
            }
            else if (token.Metadata is KotlinCodeBlockMetadata kotlinMetadata)
            {
                await kotlinMetadata.ParseInlinesAsync(async inlineToken =>
                {
                    var value = Markup.Escape(inlineToken.Value);
                    var colored = inlineToken.TokenType switch
                    {
                        KotlinTokenType.Keyword => new Markup($"[blue]{value}[/]"),
                        KotlinTokenType.Identifier => new Markup($"[cyan]{value}[/]"),
                        KotlinTokenType.StringValue => new Markup($"[green]{value}[/]"),
                        KotlinTokenType.Number => new Markup($"[magenta]{value}[/]"),
                        KotlinTokenType.Operator => new Markup($"[yellow]{value}[/]"),
                        KotlinTokenType.Comment => new Markup($"[grey]{value}[/]"),
                        KotlinTokenType.Whitespace => new Markup($"[grey]{value}[/]"),
                        _ => new Markup(value)
                    };
                    WriteOutput(colored, inlineToken.Value);
                });
            }
            else if (token.Metadata is GoCodeBlockMetadata goMetadata)
            {
                await goMetadata.ParseInlinesAsync(async inlineToken =>
                {
                    var value = Markup.Escape(inlineToken.Value);
                    var colored = inlineToken.TokenType switch
                    {
                        GoTokenType.Keyword => new Markup($"[blue]{value}[/]"),
                        GoTokenType.Identifier => new Markup($"[cyan]{value}[/]"),
                        GoTokenType.StringValue => new Markup($"[green]{value}[/]"),
                        GoTokenType.Number => new Markup($"[magenta]{value}[/]"),
                        GoTokenType.Operator => new Markup($"[yellow]{value}[/]"),
                        GoTokenType.Comment => new Markup($"[grey]{value}[/]"),
                        GoTokenType.Whitespace => new Markup($"[grey]{value}[/]"),
                        _ => new Markup(value)
                    };
                    WriteOutput(colored, inlineToken.Value);
                });
            }
            else if (token.Metadata is SwiftCodeBlockMetadata swiftMetadata)
            {
                await swiftMetadata.ParseInlinesAsync(async inlineToken =>
                {
                    var value = Markup.Escape(inlineToken.Value);
                    var colored = inlineToken.TokenType switch
                    {
                        SwiftTokenType.Keyword => new Markup($"[blue]{value}[/]"),
                        SwiftTokenType.Identifier => new Markup($"[cyan]{value}[/]"),
                        SwiftTokenType.StringValue => new Markup($"[green]{value}[/]"),
                        SwiftTokenType.Number => new Markup($"[magenta]{value}[/]"),
                        SwiftTokenType.Operator => new Markup($"[yellow]{value}[/]"),
                        SwiftTokenType.Comment => new Markup($"[grey]{value}[/]"),
                        SwiftTokenType.Whitespace => new Markup($"[grey]{value}[/]"),
                        _ => new Markup(value)
                    };
                    WriteOutput(colored, inlineToken.Value);
                });
            }
            else if (token.Metadata is JavaCodeBlockMetadata javaMetadata)
            {
                await javaMetadata.ParseInlinesAsync(async inlineToken =>
                {
                    var value = Markup.Escape(inlineToken.Value);
                    var colored = inlineToken.TokenType switch
                    {
                        JavaTokenType.Keyword => new Markup($"[blue]{value}[/]"),
                        JavaTokenType.Identifier => new Markup($"[cyan]{value}[/]"),
                        JavaTokenType.StringValue => new Markup($"[green]{value}[/]"),
                        JavaTokenType.Number => new Markup($"[magenta]{value}[/]"),
                        JavaTokenType.Operator => new Markup($"[yellow]{value}[/]"),
                        JavaTokenType.Comment => new Markup($"[grey]{value}[/]"),
                        JavaTokenType.Whitespace => new Markup($"[grey]{value}[/]"),
                        _ => new Markup(value)
                    };
                    WriteOutput(colored, inlineToken.Value);
                });
            }
            else if (token.Metadata is TableMetadata tableMetadata)
            {
                // Tables stream their structure: TableRow opens a row, TableCell a cell,
                // TableAlignments the delimiter. Each row renders as one line of
                // pipe-separated cells (grey pipes; the cell content goes through the
                // regular inline rendering), and the alignments are replayed as a
                // generated delimiter line.
                var rowOpen = false;
                await tableMetadata.ParseInlinesAsync(async inlineToken =>
                {
                    switch (inlineToken.TokenType)
                    {
                        case MarkdownTokenType.TableRow:
                            if (rowOpen)
                            {
                                WriteOutput(new Markup("[grey]|[/]"), "|", "[grey]|[/]");
                                rowOpen = false;
                            }
                            WriteOutputLineBreak();
                            rowOpen = true;
                            break;
                        case MarkdownTokenType.TableCell:
                            WriteOutput(new Markup("[grey]|[/]"), "|", "[grey]|[/]");
                            break;
                        case MarkdownTokenType.TableAlignments:
                            if (rowOpen)
                            {
                                WriteOutput(new Markup("[grey]|[/]"), "|", "[grey]|[/]");
                                rowOpen = false;
                            }
                            WriteOutputLineBreak();
                            var cells = (tableMetadata.Alignments ?? new List<NTokenizers.Markdown.Metadata.Justify>())
                                .Select(a => a switch
                                {
                                    NTokenizers.Markdown.Metadata.Justify.Center => ":--:",
                                    NTokenizers.Markdown.Metadata.Justify.Right => "--:",
                                    _ => "---"
                                });
                            var delimText = "|" + string.Join("|", cells) + "|";
                            WriteOutput(new Markup($"[grey]{delimText}[/]"), delimText, $"[grey]{delimText}[/]");
                            break;
                        default:
                            await RenderTokenAsync(inlineToken);
                            break;
                    }
                });
                if (rowOpen)
                {
                    WriteOutput(new Markup("[grey]|[/]"), "|", "[grey]|[/]");
                }
            }
            else if (token.Metadata is PythonCodeBlockMetadata pythonMetadata)
            {
                await pythonMetadata.ParseInlinesAsync(async inlineToken =>
                {
                    var value = Markup.Escape(inlineToken.Value);
                    var colored = inlineToken.TokenType switch
                    {
                        PythonTokenType.Keyword => new Markup($"[blue]{value}[/]"),
                        PythonTokenType.Identifier => new Markup($"[cyan]{value}[/]"),
                        PythonTokenType.StringValue => new Markup($"[green]{value}[/]"),
                        PythonTokenType.Number => new Markup($"[magenta]{value}[/]"),
                        PythonTokenType.Operator => new Markup($"[yellow]{value}[/]"),
                        PythonTokenType.Comment => new Markup($"[grey]{value}[/]"),
                        PythonTokenType.Whitespace => new Markup($"[grey]{value}[/]"),
                        _ => new Markup(value)
                    };
                    WriteOutput(colored, inlineToken.Value);
                });
            }
            else
            {
                // Handle regular markup tokens
                var value = Markup.Escape(token.Value);
                var markupText = token.TokenType switch
                {
                    MarkdownTokenType.Text => value,
                    MarkdownTokenType.Bold => $"[bold]{value}[/]",
                    MarkdownTokenType.Italic => $"[italic]{value}[/]",
                    _ => value
                };

                WriteOutput(new Markup(markupText), token.Value, markupText);
            }

            // Block metadata (headings, blockquotes, lists, code blocks, tables, ...) is
            // followed by a line break. Inline metadata is not: a link or emoji stays inside
            // its paragraph, and a footnote reference carries no inline content at all.
            if (token.Metadata is not null and not FootnoteMetadata and not LinkMetadata and not EmojiMetadata)
            {
                WriteOutputLineBreak();
            }
        }

        // Parse markup
        await MarkdownTokenizer.Create().ParseAsync(reader, onToken: async token => await RenderTokenAsync(token));

        await writerTask;

        Console.WriteLine();
        Console.WriteLine("Done.");
    }

    private static Panel CreateQuotePanel(string markup) =>
        new Panel(new Markup(markup))
            //.Header("Quote")
            .Border(new LeftBoxBorder())
            .BorderColor(Color.Grey);

    private static void WriteOutput(Markup markup, string text, string? markupText = null)
    {
        if (_livePanelMarkup is null)
        {
            AnsiConsole.Write(markup);
        }
        else
        {
            _livePanelMarkup.Append(markupText ?? Markup.Escape(text));
            _livePanelContext?.UpdateTarget(CreateQuotePanel(_livePanelMarkup.ToString()));
        }
        UpdateLineState(text);
    }

    private static void WriteOutput(string text)
    {
        if (_livePanelMarkup is null)
        {
            AnsiConsole.Write(text);
        }
        else
        {
            _livePanelMarkup.Append(Markup.Escape(text));
            _livePanelContext?.UpdateTarget(CreateQuotePanel(_livePanelMarkup.ToString()));
        }
        UpdateLineState(text);
    }

    private static void WriteOutputLineBreak()
    {
        if (_trailingLineBreaks == 0)
        {
            WriteOutput("\n");
        }
    }

    private static void WriteOutputBlankLine()
    {
        while (_trailingLineBreaks < 2)
        {
            WriteOutput("\n");
        }
    }

    private static void UpdateLineState(string text)
    {
        for (var i = 0; i < text.Length; i++)
        {
            if (text[i] == '\r')
            {
                _trailingLineBreaks++;
                if (i + 1 < text.Length && text[i + 1] == '\n')
                {
                    i++;
                }
            }
            else if (text[i] == '\n')
            {
                _trailingLineBreaks++;
            }
            else
            {
                _trailingLineBreaks = 0;
            }
        }
    }

    private static async Task HandleScript(TypeScriptCodeBlockMetadata tsMetadata)
    {
        await tsMetadata.ParseInlinesAsync(async inlineToken =>
        {
            var value = Markup.Escape(inlineToken.Value);
            var colored = inlineToken.TokenType switch
            {
                TypescriptTokenType.Identifier => new Markup($"[cyan]{value}[/]"),
                TypescriptTokenType.Keyword => new Markup($"[blue]{value}[/]"),
                TypescriptTokenType.StringValue => new Markup($"[green]{value}[/]"),
                TypescriptTokenType.Number => new Markup($"[magenta]{value}[/]"),
                TypescriptTokenType.Operator => new Markup($"[yellow]{value}[/]"),
                TypescriptTokenType.Comment => new Markup($"[grey]{value}[/]"),
                TypescriptTokenType.Whitespace => new Markup($"[grey]{value}[/]"),
                _ => new Markup(value)
            };
            WriteOutput(colored, inlineToken.Value);
        });
    }

    private static async Task HandleCss(CssCodeBlockMetadata cssMetadata)
    {
        await cssMetadata.ParseInlinesAsync(async inlineToken =>
        {
            var value = Markup.Escape(inlineToken.Value);
            var colored = inlineToken.TokenType switch
            {
                CssTokenType.Identifier => new Markup($"[white]{value}[/]"),
                CssTokenType.Number => new Markup($"[magenta]{value}[/]"),
                CssTokenType.Operator => new Markup($"[yellow]{value}[/]"),
                CssTokenType.Selector => new Markup($"[yellow]{value}[/]"),
                CssTokenType.Comment => new Markup($"[green]{value}[/]"),
                CssTokenType.Whitespace => new Markup($"[grey]{value}[/]"),
                _ => new Markup(value)
            };
            WriteOutput(colored, inlineToken.Value);
        });
    }

    static async Task EmitSlowlyAsync(string markdown, Stream output)
    {
        var rng = new Random();
        byte[] bytes = Encoding.UTF8.GetBytes(markdown);

        foreach (var b in bytes)
        {
            await output.WriteAsync(new[] { b }.AsMemory(0, 1));
            await output.FlushAsync();
            //await Task.Delay(rng.Next(0, 2));
        }

        output.Close(); // EOF
    }
}

internal sealed class LeftBoxBorder : BoxBorder
{
    public override string GetPart(BoxBorderPart part) => part switch
    {
        BoxBorderPart.TopLeft => "│",
        BoxBorderPart.Left => "│",
        BoxBorderPart.BottomLeft => "│",
        _ => " "
    };
}
