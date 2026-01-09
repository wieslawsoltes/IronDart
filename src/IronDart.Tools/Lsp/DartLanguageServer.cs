// Copyright (c) IronDart Contributors. All rights reserved.
// Licensed under the MIT License.

using System.Text;
using System.Text.Json;

namespace IronDart.Tools.Lsp;

/// <summary>
/// Dart Language Server implementing the Language Server Protocol.
/// </summary>
public class DartLanguageServer
{
    private readonly Dictionary<string, TextDocumentItem> _openDocuments = new();
    private readonly Dictionary<string, List<Diagnostic>> _diagnostics = new();
    private bool _initialized;
    private bool _shutdown;
    private string? _rootUri;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
    };

    /// <summary>
    /// Processes a JSON-RPC request and returns a response.
    /// </summary>
    public JsonRpcResponse? ProcessRequest(JsonRpcRequest request)
    {
        if (_shutdown && request.Method != LspMessageTypes.Exit)
        {
            return CreateErrorResponse(request.Id, JsonRpcError.ErrorCodes.InvalidRequest, "Server is shutting down");
        }

        return request.Method switch
        {
            LspMessageTypes.Initialize => HandleInitialize(request),
            LspMessageTypes.Shutdown => HandleShutdown(request),
            LspMessageTypes.TextDocumentCompletion => HandleCompletion(request),
            LspMessageTypes.TextDocumentHover => HandleHover(request),
            LspMessageTypes.TextDocumentDefinition => HandleDefinition(request),
            LspMessageTypes.TextDocumentReferences => HandleReferences(request),
            LspMessageTypes.TextDocumentDocumentSymbol => HandleDocumentSymbol(request),
            LspMessageTypes.TextDocumentFormatting => HandleFormatting(request),
            LspMessageTypes.TextDocumentRename => HandleRename(request),
            LspMessageTypes.WorkspaceSymbol => HandleWorkspaceSymbol(request),
            _ => request.Id.HasValue 
                ? CreateErrorResponse(request.Id, JsonRpcError.ErrorCodes.MethodNotFound, $"Method not found: {request.Method}")
                : null
        };
    }

    /// <summary>
    /// Processes a JSON-RPC notification (no response expected).
    /// </summary>
    public void ProcessNotification(JsonRpcNotification notification)
    {
        switch (notification.Method)
        {
            case LspMessageTypes.Initialized:
                _initialized = true;
                break;
            case LspMessageTypes.Exit:
                Environment.Exit(_shutdown ? 0 : 1);
                break;
            case LspMessageTypes.TextDocumentDidOpen:
                HandleDidOpen(notification);
                break;
            case LspMessageTypes.TextDocumentDidChange:
                HandleDidChange(notification);
                break;
            case LspMessageTypes.TextDocumentDidClose:
                HandleDidClose(notification);
                break;
            case LspMessageTypes.TextDocumentDidSave:
                HandleDidSave(notification);
                break;
        }
    }

    private JsonRpcResponse HandleInitialize(JsonRpcRequest request)
    {
        InitializeParams? initParams = null;
        if (request.Params.HasValue)
        {
            initParams = JsonSerializer.Deserialize<InitializeParams>(request.Params.Value.GetRawText(), JsonOptions);
        }

        _rootUri = initParams?.RootUri;

        var result = new InitializeResult
        {
            Capabilities = new ServerCapabilities
            {
                TextDocumentSync = new TextDocumentSyncOptions
                {
                    OpenClose = true,
                    Change = TextDocumentSyncKind.Full,
                    Save = new SaveOptions { IncludeText = true }
                },
                CompletionProvider = new CompletionOptions
                {
                    TriggerCharacters = new List<string> { ".", ":" },
                    ResolveProvider = false
                },
                HoverProvider = true,
                DefinitionProvider = true,
                ReferencesProvider = true,
                DocumentSymbolProvider = true,
                WorkspaceSymbolProvider = true,
                DocumentFormattingProvider = true,
                RenameProvider = true,
                CodeActionProvider = true
            },
            ServerInfo = new ServerInfo
            {
                Name = "IronDart Language Server",
                Version = "1.0.0"
            }
        };

        return CreateResponse(request.Id, result);
    }

    private JsonRpcResponse HandleShutdown(JsonRpcRequest request)
    {
        _shutdown = true;
        return CreateResponse(request.Id, null);
    }

    private JsonRpcResponse HandleCompletion(JsonRpcRequest request)
    {
        var completions = new List<CompletionItem>();

        // Add Dart keywords
        var keywords = new[]
        {
            "abstract", "as", "assert", "async", "await", "break", "case", "catch",
            "class", "const", "continue", "covariant", "default", "deferred", "do",
            "dynamic", "else", "enum", "export", "extends", "extension", "external",
            "factory", "false", "final", "finally", "for", "Function", "get", "hide",
            "if", "implements", "import", "in", "interface", "is", "late", "library",
            "mixin", "new", "null", "on", "operator", "part", "required", "rethrow",
            "return", "set", "show", "static", "super", "switch", "sync", "this",
            "throw", "true", "try", "typedef", "var", "void", "while", "with", "yield"
        };

        foreach (var keyword in keywords)
        {
            completions.Add(new CompletionItem
            {
                Label = keyword,
                Kind = CompletionItemKind.Keyword,
                Detail = "Dart keyword"
            });
        }

        // Add common types
        var types = new[]
        {
            ("int", "Integer type"),
            ("double", "Double-precision floating point"),
            ("String", "String type"),
            ("bool", "Boolean type"),
            ("List", "List collection"),
            ("Map", "Map collection"),
            ("Set", "Set collection"),
            ("Future", "Asynchronous computation"),
            ("Stream", "Sequence of asynchronous events"),
            ("Object", "Base class for all Dart objects"),
            ("dynamic", "Dynamic type"),
            ("void", "Void return type"),
            ("Never", "Bottom type"),
            ("Null", "Null type")
        };

        foreach (var (name, detail) in types)
        {
            completions.Add(new CompletionItem
            {
                Label = name,
                Kind = CompletionItemKind.Class,
                Detail = detail
            });
        }

        // Add common code snippets
        completions.Add(new CompletionItem
        {
            Label = "main",
            Kind = CompletionItemKind.Snippet,
            Detail = "Main function",
            InsertText = "void main() {\n  $0\n}",
            InsertTextFormat = InsertTextFormat.Snippet
        });

        completions.Add(new CompletionItem
        {
            Label = "class",
            Kind = CompletionItemKind.Snippet,
            Detail = "Class declaration",
            InsertText = "class ${1:ClassName} {\n  $0\n}",
            InsertTextFormat = InsertTextFormat.Snippet
        });

        completions.Add(new CompletionItem
        {
            Label = "for",
            Kind = CompletionItemKind.Snippet,
            Detail = "For loop",
            InsertText = "for (var ${1:i} = 0; ${1:i} < ${2:count}; ${1:i}++) {\n  $0\n}",
            InsertTextFormat = InsertTextFormat.Snippet
        });

        completions.Add(new CompletionItem
        {
            Label = "forin",
            Kind = CompletionItemKind.Snippet,
            Detail = "For-in loop",
            InsertText = "for (var ${1:item} in ${2:items}) {\n  $0\n}",
            InsertTextFormat = InsertTextFormat.Snippet
        });

        completions.Add(new CompletionItem
        {
            Label = "if",
            Kind = CompletionItemKind.Snippet,
            Detail = "If statement",
            InsertText = "if (${1:condition}) {\n  $0\n}",
            InsertTextFormat = InsertTextFormat.Snippet
        });

        completions.Add(new CompletionItem
        {
            Label = "try",
            Kind = CompletionItemKind.Snippet,
            Detail = "Try-catch block",
            InsertText = "try {\n  $1\n} catch (e) {\n  $0\n}",
            InsertTextFormat = InsertTextFormat.Snippet
        });

        return CreateResponse(request.Id, completions);
    }

    private JsonRpcResponse HandleHover(JsonRpcRequest request)
    {
        // Get the document and position from params
        TextDocumentPositionParams? posParams = null;
        if (request.Params.HasValue)
        {
            posParams = JsonSerializer.Deserialize<TextDocumentPositionParams>(request.Params.Value.GetRawText(), JsonOptions);
        }

        if (posParams != null && _openDocuments.TryGetValue(posParams.TextDocument.Uri, out var doc))
        {
            var word = GetWordAtPosition(doc.Text, posParams.Position);
            if (!string.IsNullOrEmpty(word))
            {
                var hoverText = GetHoverInfo(word);
                if (hoverText != null)
                {
                    return CreateResponse(request.Id, new Hover
                    {
                        Contents = new MarkupContent
                        {
                            Kind = MarkupContent.MarkupKind.Markdown,
                            Value = hoverText
                        }
                    });
                }
            }
        }

        return CreateResponse(request.Id, null);
    }

    private JsonRpcResponse HandleDefinition(JsonRpcRequest request)
    {
        // TODO: Implement go-to-definition using symbol analysis
        return CreateResponse(request.Id, null);
    }

    private JsonRpcResponse HandleReferences(JsonRpcRequest request)
    {
        // TODO: Implement find references
        return CreateResponse(request.Id, new List<Location>());
    }

    private JsonRpcResponse HandleDocumentSymbol(JsonRpcRequest request)
    {
        var symbols = new List<DocumentSymbol>();

        TextDocumentIdentifier? docId = null;
        if (request.Params.HasValue)
        {
            var paramsObj = JsonSerializer.Deserialize<JsonElement>(request.Params.Value.GetRawText(), JsonOptions);
            if (paramsObj.TryGetProperty("textDocument", out var tdProp))
            {
                docId = JsonSerializer.Deserialize<TextDocumentIdentifier>(tdProp.GetRawText(), JsonOptions);
            }
        }

        if (docId != null && _openDocuments.TryGetValue(docId.Uri, out var doc))
        {
            // Simple symbol extraction based on regex patterns
            var lines = doc.Text.Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                var line = lines[i].Trim();

                // Detect class declarations
                if (line.StartsWith("class "))
                {
                    var match = System.Text.RegularExpressions.Regex.Match(line, @"class\s+(\w+)");
                    if (match.Success)
                    {
                        symbols.Add(new DocumentSymbol
                        {
                            Name = match.Groups[1].Value,
                            Kind = SymbolKind.Class,
                            Range = new Range
                            {
                                Start = new Position { Line = i, Character = 0 },
                                End = new Position { Line = i, Character = line.Length }
                            },
                            SelectionRange = new Range
                            {
                                Start = new Position { Line = i, Character = match.Groups[1].Index },
                                End = new Position { Line = i, Character = match.Groups[1].Index + match.Groups[1].Length }
                            }
                        });
                    }
                }

                // Detect function declarations
                var funcMatch = System.Text.RegularExpressions.Regex.Match(line, @"^\s*(?:void|int|double|String|bool|Future|dynamic|var|\w+)\s+(\w+)\s*\(");
                if (funcMatch.Success && !line.StartsWith("class "))
                {
                    var isMethod = symbols.Count > 0 && symbols[^1].Kind == SymbolKind.Class;
                    symbols.Add(new DocumentSymbol
                    {
                        Name = funcMatch.Groups[1].Value,
                        Kind = isMethod ? SymbolKind.Method : SymbolKind.Function,
                        Range = new Range
                        {
                            Start = new Position { Line = i, Character = 0 },
                            End = new Position { Line = i, Character = line.Length }
                        },
                        SelectionRange = new Range
                        {
                            Start = new Position { Line = i, Character = funcMatch.Groups[1].Index },
                            End = new Position { Line = i, Character = funcMatch.Groups[1].Index + funcMatch.Groups[1].Length }
                        }
                    });
                }
            }
        }

        return CreateResponse(request.Id, symbols);
    }

    private JsonRpcResponse HandleFormatting(JsonRpcRequest request)
    {
        // TODO: Implement formatting using the FormatCommand logic
        return CreateResponse(request.Id, new List<object>());
    }

    private JsonRpcResponse HandleRename(JsonRpcRequest request)
    {
        // TODO: Implement rename refactoring
        return CreateResponse(request.Id, null);
    }

    private JsonRpcResponse HandleWorkspaceSymbol(JsonRpcRequest request)
    {
        // TODO: Implement workspace symbol search
        return CreateResponse(request.Id, new List<object>());
    }

    private void HandleDidOpen(JsonRpcNotification notification)
    {
        if (notification.Params is JsonElement paramsElement)
        {
            var rawText = paramsElement.GetRawText();
            var openParams = JsonSerializer.Deserialize<JsonElement>(rawText, JsonOptions);
            if (openParams.TryGetProperty("textDocument", out var tdProp))
            {
                var textDoc = JsonSerializer.Deserialize<TextDocumentItem>(tdProp.GetRawText(), JsonOptions);
                if (textDoc != null)
                {
                    _openDocuments[textDoc.Uri] = textDoc;
                    ValidateDocument(textDoc.Uri, textDoc.Text);
                }
            }
        }
    }

    private void HandleDidChange(JsonRpcNotification notification)
    {
        if (notification.Params is JsonElement paramsElement)
        {
            var rawText = paramsElement.GetRawText();
            var changeParams = JsonSerializer.Deserialize<JsonElement>(rawText, JsonOptions);
            if (changeParams.TryGetProperty("textDocument", out var tdProp) &&
                changeParams.TryGetProperty("contentChanges", out var changesProp))
            {
                var docId = JsonSerializer.Deserialize<VersionedTextDocumentIdentifier>(tdProp.GetRawText(), JsonOptions);
                var changes = changesProp.EnumerateArray().ToList();

                if (docId != null && _openDocuments.TryGetValue(docId.Uri, out var doc))
                {
                    // For full sync, take the last change
                    if (changes.Count > 0)
                    {
                        var lastChange = changes[^1];
                        if (lastChange.TryGetProperty("text", out var textProp))
                        {
                            doc.Text = textProp.GetString() ?? "";
                            doc.Version = docId.Version;
                            ValidateDocument(docId.Uri, doc.Text);
                        }
                    }
                }
            }
        }
    }

    private void HandleDidClose(JsonRpcNotification notification)
    {
        if (notification.Params is JsonElement paramsElement)
        {
            var rawText = paramsElement.GetRawText();
            var closeParams = JsonSerializer.Deserialize<JsonElement>(rawText, JsonOptions);
            if (closeParams.TryGetProperty("textDocument", out var tdProp))
            {
                var docId = JsonSerializer.Deserialize<TextDocumentIdentifier>(tdProp.GetRawText(), JsonOptions);
                if (docId != null)
                {
                    _openDocuments.Remove(docId.Uri);
                    _diagnostics.Remove(docId.Uri);
                }
            }
        }
    }

    private void HandleDidSave(JsonRpcNotification notification)
    {
        if (notification.Params is JsonElement paramsElement)
        {
            var rawText = paramsElement.GetRawText();
            var saveParams = JsonSerializer.Deserialize<JsonElement>(rawText, JsonOptions);
            if (saveParams.TryGetProperty("textDocument", out var tdProp))
            {
                var docId = JsonSerializer.Deserialize<TextDocumentIdentifier>(tdProp.GetRawText(), JsonOptions);
                if (docId != null && _openDocuments.TryGetValue(docId.Uri, out var doc))
                {
                    // If text is provided in save, use it
                    if (saveParams.TryGetProperty("text", out var textProp))
                    {
                        doc.Text = textProp.GetString() ?? "";
                    }
                    ValidateDocument(docId.Uri, doc.Text);
                }
            }
        }
    }

    private void ValidateDocument(string uri, string text)
    {
        var diagnostics = new List<Diagnostic>();
        var lines = text.Split('\n');

        for (int i = 0; i < lines.Length; i++)
        {
            var line = lines[i];

            // Check for common issues
            if (line.Contains("TODO"))
            {
                var index = line.IndexOf("TODO", StringComparison.Ordinal);
                diagnostics.Add(new Diagnostic
                {
                    Range = new Range
                    {
                        Start = new Position { Line = i, Character = index },
                        End = new Position { Line = i, Character = index + 4 }
                    },
                    Severity = DiagnosticSeverity.Information,
                    Source = "irondart",
                    Message = "TODO comment"
                });
            }

            if (line.Contains("FIXME"))
            {
                var index = line.IndexOf("FIXME", StringComparison.Ordinal);
                diagnostics.Add(new Diagnostic
                {
                    Range = new Range
                    {
                        Start = new Position { Line = i, Character = index },
                        End = new Position { Line = i, Character = index + 5 }
                    },
                    Severity = DiagnosticSeverity.Warning,
                    Source = "irondart",
                    Message = "FIXME comment"
                });
            }

            // Check for print statements (might want to use proper logging)
            if (System.Text.RegularExpressions.Regex.IsMatch(line, @"\bprint\s*\("))
            {
                var match = System.Text.RegularExpressions.Regex.Match(line, @"\bprint\s*\(");
                diagnostics.Add(new Diagnostic
                {
                    Range = new Range
                    {
                        Start = new Position { Line = i, Character = match.Index },
                        End = new Position { Line = i, Character = match.Index + match.Length }
                    },
                    Severity = DiagnosticSeverity.Hint,
                    Source = "irondart",
                    Message = "Consider using a logging framework instead of print()"
                });
            }
        }

        _diagnostics[uri] = diagnostics;
    }

    private string GetWordAtPosition(string text, Position position)
    {
        var lines = text.Split('\n');
        if (position.Line >= lines.Length) return "";

        var line = lines[position.Line];
        if (position.Character >= line.Length) return "";

        // Find word boundaries
        int start = position.Character;
        int end = position.Character;

        while (start > 0 && char.IsLetterOrDigit(line[start - 1]))
        {
            start--;
        }

        while (end < line.Length && char.IsLetterOrDigit(line[end]))
        {
            end++;
        }

        return line[start..end];
    }

    private string? GetHoverInfo(string word)
    {
        // Return documentation for common Dart keywords and types
        return word switch
        {
            "int" => "**int**\n\nAn integer number.\n\nThe default implementation of `int` is 64-bit two's complement integers.",
            "double" => "**double**\n\nA double-precision floating point number.\n\nRepresentation of Dart doubles follow IEEE 754 standard.",
            "String" => "**String**\n\nA sequence of UTF-16 code units.\n\nStrings are immutable in Dart.",
            "bool" => "**bool**\n\nThe reserved words `true` and `false` denote objects that are the only instances of this class.",
            "List" => "**List<E>**\n\nAn indexable collection of objects with a length.\n\n```dart\nvar list = [1, 2, 3];\n```",
            "Map" => "**Map<K, V>**\n\nA collection of key/value pairs.\n\n```dart\nvar map = {'key': 'value'};\n```",
            "Set" => "**Set<E>**\n\nA collection of objects in which each object can occur only once.\n\n```dart\nvar set = {1, 2, 3};\n```",
            "Future" => "**Future<T>**\n\nThe result of an asynchronous computation.\n\n```dart\nFuture<String> fetchData() async {\n  return 'data';\n}\n```",
            "Stream" => "**Stream<T>**\n\nA source of asynchronous data events.\n\n```dart\nStream<int> countStream(int max) async* {\n  for (int i = 0; i < max; i++) {\n    yield i;\n  }\n}\n```",
            "async" => "**async**\n\nMarks a function body as asynchronous.\n\n```dart\nFuture<void> doSomething() async {\n  await someAsyncOperation();\n}\n```",
            "await" => "**await**\n\nWaits for an asynchronous operation to complete.\n\n```dart\nvar result = await fetchData();\n```",
            "class" => "**class**\n\nDeclares a class.\n\n```dart\nclass Person {\n  String name;\n  Person(this.name);\n}\n```",
            "extends" => "**extends**\n\nDeclares that a class inherits from another class.\n\n```dart\nclass Student extends Person {\n  int grade;\n}\n```",
            "implements" => "**implements**\n\nDeclares that a class implements an interface.\n\n```dart\nclass MyClass implements Comparable<MyClass> {\n  int compareTo(MyClass other) => 0;\n}\n```",
            "mixin" => "**mixin**\n\nDeclares a mixin for reusing code in multiple class hierarchies.\n\n```dart\nmixin Logger {\n  void log(String msg) => print(msg);\n}\n```",
            "with" => "**with**\n\nApplies a mixin to a class.\n\n```dart\nclass MyClass with Logger {\n  void doSomething() => log('done');\n}\n```",
            "void" => "**void**\n\nIndicates that a function doesn't return a value.",
            "var" => "**var**\n\nDeclares a variable with type inference.\n\n```dart\nvar name = 'Bob'; // Type inferred as String\n```",
            "final" => "**final**\n\nDeclares a single-assignment variable.\n\n```dart\nfinal name = 'Bob'; // Cannot be reassigned\n```",
            "const" => "**const**\n\nDeclares a compile-time constant.\n\n```dart\nconst pi = 3.14159;\n```",
            "late" => "**late**\n\nDeclares a late-initialized variable.\n\n```dart\nlate String description;\n```",
            "required" => "**required**\n\nMarks a named parameter as required.\n\n```dart\nvoid greet({required String name}) {}\n```",
            _ => null
        };
    }

    private static JsonRpcResponse CreateResponse(int? id, object? result)
    {
        return new JsonRpcResponse
        {
            Id = id,
            Result = result
        };
    }

    private static JsonRpcResponse CreateErrorResponse(int? id, int code, string message)
    {
        return new JsonRpcResponse
        {
            Id = id,
            Error = new JsonRpcError
            {
                Code = code,
                Message = message
            }
        };
    }

    /// <summary>
    /// Gets diagnostics for a document.
    /// </summary>
    public List<Diagnostic> GetDiagnostics(string uri)
    {
        return _diagnostics.TryGetValue(uri, out var diags) ? diags : new List<Diagnostic>();
    }
}
