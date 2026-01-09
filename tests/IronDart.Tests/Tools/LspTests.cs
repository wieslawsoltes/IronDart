// Copyright (c) IronDart Contributors. All rights reserved.
// Licensed under the MIT License.

using System.Text.Json;
using IronDart.Tools.Lsp;
using Xunit;
using LspRange = IronDart.Tools.Lsp.Range;

namespace IronDart.Tests.Tools;

/// <summary>
/// Tests for the Language Server Protocol types.
/// </summary>
public class LspTypesTests
{
    [Fact]
    public void Position_DefaultValues_AreZero()
    {
        var pos = new Position();
        Assert.Equal(0, pos.Line);
        Assert.Equal(0, pos.Character);
    }

    [Fact]
    public void Range_CanSetStartAndEnd()
    {
        var range = new LspRange
        {
            Start = new Position { Line = 1, Character = 5 },
            End = new Position { Line = 1, Character = 10 }
        };

        Assert.Equal(1, range.Start.Line);
        Assert.Equal(5, range.Start.Character);
        Assert.Equal(10, range.End.Character);
    }

    [Fact]
    public void CompletionItem_CanHaveSnippet()
    {
        var item = new CompletionItem
        {
            Label = "for",
            Kind = CompletionItemKind.Snippet,
            InsertText = "for (var i = 0; i < $1; i++) {\n  $0\n}",
            InsertTextFormat = InsertTextFormat.Snippet
        };

        Assert.Equal("for", item.Label);
        Assert.Equal(CompletionItemKind.Snippet, item.Kind);
        Assert.Equal(InsertTextFormat.Snippet, item.InsertTextFormat);
    }

    [Fact]
    public void Diagnostic_CanSetSeverity()
    {
        var diagnostic = new Diagnostic
        {
            Range = new LspRange
            {
                Start = new Position { Line = 10, Character = 0 },
                End = new Position { Line = 10, Character = 5 }
            },
            Severity = DiagnosticSeverity.Error,
            Message = "Undefined variable",
            Source = "irondart"
        };

        Assert.Equal(DiagnosticSeverity.Error, diagnostic.Severity);
        Assert.Equal("Undefined variable", diagnostic.Message);
    }

    [Fact]
    public void DocumentSymbol_CanHaveChildren()
    {
        var classSymbol = new DocumentSymbol
        {
            Name = "MyClass",
            Kind = SymbolKind.Class,
            Range = new LspRange(),
            SelectionRange = new LspRange(),
            Children = new List<DocumentSymbol>
            {
                new DocumentSymbol
                {
                    Name = "myMethod",
                    Kind = SymbolKind.Method,
                    Range = new LspRange(),
                    SelectionRange = new LspRange()
                }
            }
        };

        Assert.Single(classSymbol.Children!);
        Assert.Equal("myMethod", classSymbol.Children[0].Name);
    }

    [Fact]
    public void ServerCapabilities_CanEnableFeatures()
    {
        var capabilities = new ServerCapabilities
        {
            TextDocumentSync = new TextDocumentSyncOptions
            {
                OpenClose = true,
                Change = TextDocumentSyncKind.Full
            },
            CompletionProvider = new CompletionOptions
            {
                TriggerCharacters = new List<string> { ".", ":" }
            },
            HoverProvider = true,
            DefinitionProvider = true
        };

        Assert.True(capabilities.TextDocumentSync!.OpenClose);
        Assert.Equal(TextDocumentSyncKind.Full, capabilities.TextDocumentSync.Change);
        Assert.Equal(2, capabilities.CompletionProvider!.TriggerCharacters!.Count);
        Assert.True(capabilities.HoverProvider);
        Assert.True(capabilities.DefinitionProvider);
    }

    [Fact]
    public void JsonRpcRequest_HasCorrectDefaults()
    {
        var request = new JsonRpcRequest
        {
            Id = 1,
            Method = "initialize"
        };

        Assert.Equal("2.0", request.JsonRpc);
        Assert.Equal(1, request.Id);
        Assert.Equal("initialize", request.Method);
    }

    [Fact]
    public void JsonRpcResponse_CanHaveResult()
    {
        var response = new JsonRpcResponse
        {
            Id = 1,
            Result = new InitializeResult
            {
                Capabilities = new ServerCapabilities { HoverProvider = true }
            }
        };

        Assert.Equal("2.0", response.JsonRpc);
        Assert.Null(response.Error);
        Assert.NotNull(response.Result);
    }

    [Fact]
    public void JsonRpcResponse_CanHaveError()
    {
        var response = new JsonRpcResponse
        {
            Id = 1,
            Error = new JsonRpcError
            {
                Code = JsonRpcError.ErrorCodes.MethodNotFound,
                Message = "Method not found"
            }
        };

        Assert.Null(response.Result);
        Assert.NotNull(response.Error);
        Assert.Equal(-32601, response.Error.Code);
    }
}

/// <summary>
/// Tests for the Dart Language Server.
/// </summary>
public class DartLanguageServerTests
{
    [Fact]
    public void ProcessRequest_Initialize_ReturnsCapabilities()
    {
        var server = new DartLanguageServer();
        var request = new JsonRpcRequest
        {
            Id = 1,
            Method = "initialize",
            Params = JsonDocument.Parse(@"{""rootUri"":""file:///test""}").RootElement
        };

        var response = server.ProcessRequest(request);

        Assert.NotNull(response);
        Assert.Equal(1, response.Id);
        Assert.Null(response.Error);
        Assert.NotNull(response.Result);
    }

    [Fact]
    public void ProcessRequest_Shutdown_Succeeds()
    {
        var server = new DartLanguageServer();
        
        // Initialize first
        server.ProcessRequest(new JsonRpcRequest
        {
            Id = 1,
            Method = "initialize"
        });

        // Then shutdown
        var response = server.ProcessRequest(new JsonRpcRequest
        {
            Id = 2,
            Method = "shutdown"
        });

        Assert.NotNull(response);
        Assert.Equal(2, response.Id);
        Assert.Null(response.Error);
    }

    [Fact]
    public void ProcessRequest_Completion_ReturnsItems()
    {
        var server = new DartLanguageServer();
        
        // Initialize first
        server.ProcessRequest(new JsonRpcRequest
        {
            Id = 1,
            Method = "initialize"
        });

        var request = new JsonRpcRequest
        {
            Id = 2,
            Method = "textDocument/completion",
            Params = JsonDocument.Parse(@"{
                ""textDocument"": {""uri"": ""file:///test.dart""},
                ""position"": {""line"": 0, ""character"": 0}
            }").RootElement
        };

        var response = server.ProcessRequest(request);

        Assert.NotNull(response);
        Assert.NotNull(response.Result);
        
        // Should return keywords and common types
        var items = response.Result as List<CompletionItem>;
        Assert.NotNull(items);
        Assert.True(items.Count > 0);
    }

    [Fact]
    public void ProcessRequest_UnknownMethod_ReturnsError()
    {
        var server = new DartLanguageServer();
        
        var request = new JsonRpcRequest
        {
            Id = 1,
            Method = "unknownMethod"
        };

        var response = server.ProcessRequest(request);

        Assert.NotNull(response);
        Assert.NotNull(response.Error);
        Assert.Equal(JsonRpcError.ErrorCodes.MethodNotFound, response.Error.Code);
    }

    [Fact]
    public void ProcessNotification_DidOpen_TracksDocument()
    {
        var server = new DartLanguageServer();
        
        var notification = new JsonRpcNotification
        {
            Method = "textDocument/didOpen",
            Params = JsonDocument.Parse(@"{
                ""textDocument"": {
                    ""uri"": ""file:///test.dart"",
                    ""languageId"": ""dart"",
                    ""version"": 1,
                    ""text"": ""void main() {}""
                }
            }").RootElement
        };

        // Should not throw
        server.ProcessNotification(notification);
    }

    [Fact]
    public void ProcessNotification_DidChange_UpdatesDocument()
    {
        var server = new DartLanguageServer();
        
        // Open document first
        server.ProcessNotification(new JsonRpcNotification
        {
            Method = "textDocument/didOpen",
            Params = JsonDocument.Parse(@"{
                ""textDocument"": {
                    ""uri"": ""file:///test.dart"",
                    ""languageId"": ""dart"",
                    ""version"": 1,
                    ""text"": ""void main() {}""
                }
            }").RootElement
        });

        // Change document
        var changeNotification = new JsonRpcNotification
        {
            Method = "textDocument/didChange",
            Params = JsonDocument.Parse(@"{
                ""textDocument"": {""uri"": ""file:///test.dart"", ""version"": 2},
                ""contentChanges"": [{""text"": ""void main() { print('hello'); }""}]
            }").RootElement
        };

        // Should not throw
        server.ProcessNotification(changeNotification);
    }

    [Fact]
    public void GetDiagnostics_ReturnsEmptyList_ForUnknownDocument()
    {
        var server = new DartLanguageServer();
        var diagnostics = server.GetDiagnostics("file:///unknown.dart");
        Assert.Empty(diagnostics);
    }
}
