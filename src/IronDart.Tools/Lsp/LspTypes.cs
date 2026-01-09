// Copyright (c) IronDart Contributors. All rights reserved.
// Licensed under the MIT License.

using System.Text.Json;
using System.Text.Json.Serialization;

namespace IronDart.Tools.Lsp;

/// <summary>
/// Language Server Protocol message types.
/// </summary>
public static class LspMessageTypes
{
    public const string Initialize = "initialize";
    public const string Initialized = "initialized";
    public const string Shutdown = "shutdown";
    public const string Exit = "exit";
    public const string TextDocumentDidOpen = "textDocument/didOpen";
    public const string TextDocumentDidChange = "textDocument/didChange";
    public const string TextDocumentDidClose = "textDocument/didClose";
    public const string TextDocumentDidSave = "textDocument/didSave";
    public const string TextDocumentCompletion = "textDocument/completion";
    public const string TextDocumentHover = "textDocument/hover";
    public const string TextDocumentDefinition = "textDocument/definition";
    public const string TextDocumentReferences = "textDocument/references";
    public const string TextDocumentSignatureHelp = "textDocument/signatureHelp";
    public const string TextDocumentDocumentSymbol = "textDocument/documentSymbol";
    public const string TextDocumentFormatting = "textDocument/formatting";
    public const string TextDocumentRename = "textDocument/rename";
    public const string TextDocumentCodeAction = "textDocument/codeAction";
    public const string TextDocumentPublishDiagnostics = "textDocument/publishDiagnostics";
    public const string WorkspaceSymbol = "workspace/symbol";
    public const string WorkspaceDidChangeConfiguration = "workspace/didChangeConfiguration";
}

/// <summary>
/// Base class for JSON-RPC messages.
/// </summary>
public abstract class JsonRpcMessage
{
    [JsonPropertyName("jsonrpc")]
    public string JsonRpc { get; set; } = "2.0";
}

/// <summary>
/// JSON-RPC request message.
/// </summary>
public class JsonRpcRequest : JsonRpcMessage
{
    [JsonPropertyName("id")]
    public int? Id { get; set; }

    [JsonPropertyName("method")]
    public string Method { get; set; } = "";

    [JsonPropertyName("params")]
    public JsonElement? Params { get; set; }
}

/// <summary>
/// JSON-RPC response message.
/// </summary>
public class JsonRpcResponse : JsonRpcMessage
{
    [JsonPropertyName("id")]
    public int? Id { get; set; }

    [JsonPropertyName("result")]
    public object? Result { get; set; }

    [JsonPropertyName("error")]
    public JsonRpcError? Error { get; set; }
}

/// <summary>
/// JSON-RPC error object.
/// </summary>
public class JsonRpcError
{
    [JsonPropertyName("code")]
    public int Code { get; set; }

    [JsonPropertyName("message")]
    public string Message { get; set; } = "";

    [JsonPropertyName("data")]
    public object? Data { get; set; }

    public static class ErrorCodes
    {
        public const int ParseError = -32700;
        public const int InvalidRequest = -32600;
        public const int MethodNotFound = -32601;
        public const int InvalidParams = -32602;
        public const int InternalError = -32603;
        public const int ServerNotInitialized = -32002;
        public const int UnknownErrorCode = -32001;
        public const int RequestCancelled = -32800;
        public const int ContentModified = -32801;
    }
}

/// <summary>
/// JSON-RPC notification message (no id, no response expected).
/// </summary>
public class JsonRpcNotification : JsonRpcMessage
{
    [JsonPropertyName("method")]
    public string Method { get; set; } = "";

    [JsonPropertyName("params")]
    public object? Params { get; set; }
}

/// <summary>
/// Position in a text document (0-based line and character).
/// </summary>
public class Position
{
    [JsonPropertyName("line")]
    public int Line { get; set; }

    [JsonPropertyName("character")]
    public int Character { get; set; }
}

/// <summary>
/// Range in a text document.
/// </summary>
public class Range
{
    [JsonPropertyName("start")]
    public Position Start { get; set; } = new();

    [JsonPropertyName("end")]
    public Position End { get; set; } = new();
}

/// <summary>
/// Location in a text document.
/// </summary>
public class Location
{
    [JsonPropertyName("uri")]
    public string Uri { get; set; } = "";

    [JsonPropertyName("range")]
    public Range Range { get; set; } = new();
}

/// <summary>
/// Text document identifier.
/// </summary>
public class TextDocumentIdentifier
{
    [JsonPropertyName("uri")]
    public string Uri { get; set; } = "";
}

/// <summary>
/// Versioned text document identifier.
/// </summary>
public class VersionedTextDocumentIdentifier : TextDocumentIdentifier
{
    [JsonPropertyName("version")]
    public int Version { get; set; }
}

/// <summary>
/// Text document item for didOpen notification.
/// </summary>
public class TextDocumentItem
{
    [JsonPropertyName("uri")]
    public string Uri { get; set; } = "";

    [JsonPropertyName("languageId")]
    public string LanguageId { get; set; } = "";

    [JsonPropertyName("version")]
    public int Version { get; set; }

    [JsonPropertyName("text")]
    public string Text { get; set; } = "";
}

/// <summary>
/// Text document position parameters.
/// </summary>
public class TextDocumentPositionParams
{
    [JsonPropertyName("textDocument")]
    public TextDocumentIdentifier TextDocument { get; set; } = new();

    [JsonPropertyName("position")]
    public Position Position { get; set; } = new();
}

/// <summary>
/// Completion item.
/// </summary>
public class CompletionItem
{
    [JsonPropertyName("label")]
    public string Label { get; set; } = "";

    [JsonPropertyName("kind")]
    public CompletionItemKind? Kind { get; set; }

    [JsonPropertyName("detail")]
    public string? Detail { get; set; }

    [JsonPropertyName("documentation")]
    public string? Documentation { get; set; }

    [JsonPropertyName("deprecated")]
    public bool? Deprecated { get; set; }

    [JsonPropertyName("insertText")]
    public string? InsertText { get; set; }

    [JsonPropertyName("insertTextFormat")]
    public InsertTextFormat? InsertTextFormat { get; set; }

    [JsonPropertyName("filterText")]
    public string? FilterText { get; set; }

    [JsonPropertyName("sortText")]
    public string? SortText { get; set; }
}

/// <summary>
/// Completion item kinds.
/// </summary>
public enum CompletionItemKind
{
    Text = 1,
    Method = 2,
    Function = 3,
    Constructor = 4,
    Field = 5,
    Variable = 6,
    Class = 7,
    Interface = 8,
    Module = 9,
    Property = 10,
    Unit = 11,
    Value = 12,
    Enum = 13,
    Keyword = 14,
    Snippet = 15,
    Color = 16,
    File = 17,
    Reference = 18,
    Folder = 19,
    EnumMember = 20,
    Constant = 21,
    Struct = 22,
    Event = 23,
    Operator = 24,
    TypeParameter = 25
}

/// <summary>
/// Insert text format.
/// </summary>
public enum InsertTextFormat
{
    PlainText = 1,
    Snippet = 2
}

/// <summary>
/// Hover response.
/// </summary>
public class Hover
{
    [JsonPropertyName("contents")]
    public MarkupContent Contents { get; set; } = new();

    [JsonPropertyName("range")]
    public Range? Range { get; set; }
}

/// <summary>
/// Markup content.
/// </summary>
public class MarkupContent
{
    [JsonPropertyName("kind")]
    public string Kind { get; set; } = "plaintext";

    [JsonPropertyName("value")]
    public string Value { get; set; } = "";

    public static class MarkupKind
    {
        public const string PlainText = "plaintext";
        public const string Markdown = "markdown";
    }
}

/// <summary>
/// Diagnostic message.
/// </summary>
public class Diagnostic
{
    [JsonPropertyName("range")]
    public Range Range { get; set; } = new();

    [JsonPropertyName("severity")]
    public DiagnosticSeverity? Severity { get; set; }

    [JsonPropertyName("code")]
    public string? Code { get; set; }

    [JsonPropertyName("source")]
    public string? Source { get; set; }

    [JsonPropertyName("message")]
    public string Message { get; set; } = "";

    [JsonPropertyName("relatedInformation")]
    public List<DiagnosticRelatedInformation>? RelatedInformation { get; set; }
}

/// <summary>
/// Diagnostic severity levels.
/// </summary>
public enum DiagnosticSeverity
{
    Error = 1,
    Warning = 2,
    Information = 3,
    Hint = 4
}

/// <summary>
/// Related information for a diagnostic.
/// </summary>
public class DiagnosticRelatedInformation
{
    [JsonPropertyName("location")]
    public Location Location { get; set; } = new();

    [JsonPropertyName("message")]
    public string Message { get; set; } = "";
}

/// <summary>
/// Document symbol.
/// </summary>
public class DocumentSymbol
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("detail")]
    public string? Detail { get; set; }

    [JsonPropertyName("kind")]
    public SymbolKind Kind { get; set; }

    [JsonPropertyName("deprecated")]
    public bool? Deprecated { get; set; }

    [JsonPropertyName("range")]
    public Range Range { get; set; } = new();

    [JsonPropertyName("selectionRange")]
    public Range SelectionRange { get; set; } = new();

    [JsonPropertyName("children")]
    public List<DocumentSymbol>? Children { get; set; }
}

/// <summary>
/// Symbol kinds.
/// </summary>
public enum SymbolKind
{
    File = 1,
    Module = 2,
    Namespace = 3,
    Package = 4,
    Class = 5,
    Method = 6,
    Property = 7,
    Field = 8,
    Constructor = 9,
    Enum = 10,
    Interface = 11,
    Function = 12,
    Variable = 13,
    Constant = 14,
    String = 15,
    Number = 16,
    Boolean = 17,
    Array = 18,
    Object = 19,
    Key = 20,
    Null = 21,
    EnumMember = 22,
    Struct = 23,
    Event = 24,
    Operator = 25,
    TypeParameter = 26
}

/// <summary>
/// Initialize params.
/// </summary>
public class InitializeParams
{
    [JsonPropertyName("processId")]
    public int? ProcessId { get; set; }

    [JsonPropertyName("rootUri")]
    public string? RootUri { get; set; }

    [JsonPropertyName("rootPath")]
    public string? RootPath { get; set; }

    [JsonPropertyName("capabilities")]
    public ClientCapabilities? Capabilities { get; set; }

    [JsonPropertyName("trace")]
    public string? Trace { get; set; }

    [JsonPropertyName("workspaceFolders")]
    public List<WorkspaceFolder>? WorkspaceFolders { get; set; }
}

/// <summary>
/// Client capabilities.
/// </summary>
public class ClientCapabilities
{
    [JsonPropertyName("workspace")]
    public WorkspaceClientCapabilities? Workspace { get; set; }

    [JsonPropertyName("textDocument")]
    public TextDocumentClientCapabilities? TextDocument { get; set; }
}

/// <summary>
/// Workspace client capabilities.
/// </summary>
public class WorkspaceClientCapabilities
{
    [JsonPropertyName("applyEdit")]
    public bool? ApplyEdit { get; set; }

    [JsonPropertyName("workspaceEdit")]
    public WorkspaceEditCapabilities? WorkspaceEdit { get; set; }

    [JsonPropertyName("symbol")]
    public SymbolCapabilities? Symbol { get; set; }
}

/// <summary>
/// Workspace edit capabilities.
/// </summary>
public class WorkspaceEditCapabilities
{
    [JsonPropertyName("documentChanges")]
    public bool? DocumentChanges { get; set; }
}

/// <summary>
/// Symbol capabilities.
/// </summary>
public class SymbolCapabilities
{
    [JsonPropertyName("dynamicRegistration")]
    public bool? DynamicRegistration { get; set; }
}

/// <summary>
/// Text document client capabilities.
/// </summary>
public class TextDocumentClientCapabilities
{
    [JsonPropertyName("completion")]
    public CompletionCapabilities? Completion { get; set; }

    [JsonPropertyName("hover")]
    public HoverCapabilities? Hover { get; set; }
}

/// <summary>
/// Completion capabilities.
/// </summary>
public class CompletionCapabilities
{
    [JsonPropertyName("dynamicRegistration")]
    public bool? DynamicRegistration { get; set; }

    [JsonPropertyName("completionItem")]
    public CompletionItemCapabilities? CompletionItem { get; set; }
}

/// <summary>
/// Completion item capabilities.
/// </summary>
public class CompletionItemCapabilities
{
    [JsonPropertyName("snippetSupport")]
    public bool? SnippetSupport { get; set; }

    [JsonPropertyName("commitCharactersSupport")]
    public bool? CommitCharactersSupport { get; set; }

    [JsonPropertyName("documentationFormat")]
    public List<string>? DocumentationFormat { get; set; }

    [JsonPropertyName("deprecatedSupport")]
    public bool? DeprecatedSupport { get; set; }
}

/// <summary>
/// Hover capabilities.
/// </summary>
public class HoverCapabilities
{
    [JsonPropertyName("dynamicRegistration")]
    public bool? DynamicRegistration { get; set; }

    [JsonPropertyName("contentFormat")]
    public List<string>? ContentFormat { get; set; }
}

/// <summary>
/// Workspace folder.
/// </summary>
public class WorkspaceFolder
{
    [JsonPropertyName("uri")]
    public string Uri { get; set; } = "";

    [JsonPropertyName("name")]
    public string Name { get; set; } = "";
}

/// <summary>
/// Initialize result.
/// </summary>
public class InitializeResult
{
    [JsonPropertyName("capabilities")]
    public ServerCapabilities Capabilities { get; set; } = new();

    [JsonPropertyName("serverInfo")]
    public ServerInfo? ServerInfo { get; set; }
}

/// <summary>
/// Server capabilities.
/// </summary>
public class ServerCapabilities
{
    [JsonPropertyName("textDocumentSync")]
    public TextDocumentSyncOptions? TextDocumentSync { get; set; }

    [JsonPropertyName("completionProvider")]
    public CompletionOptions? CompletionProvider { get; set; }

    [JsonPropertyName("hoverProvider")]
    public bool? HoverProvider { get; set; }

    [JsonPropertyName("definitionProvider")]
    public bool? DefinitionProvider { get; set; }

    [JsonPropertyName("referencesProvider")]
    public bool? ReferencesProvider { get; set; }

    [JsonPropertyName("documentSymbolProvider")]
    public bool? DocumentSymbolProvider { get; set; }

    [JsonPropertyName("workspaceSymbolProvider")]
    public bool? WorkspaceSymbolProvider { get; set; }

    [JsonPropertyName("codeActionProvider")]
    public bool? CodeActionProvider { get; set; }

    [JsonPropertyName("documentFormattingProvider")]
    public bool? DocumentFormattingProvider { get; set; }

    [JsonPropertyName("renameProvider")]
    public bool? RenameProvider { get; set; }
}

/// <summary>
/// Text document sync options.
/// </summary>
public class TextDocumentSyncOptions
{
    [JsonPropertyName("openClose")]
    public bool? OpenClose { get; set; }

    [JsonPropertyName("change")]
    public TextDocumentSyncKind? Change { get; set; }

    [JsonPropertyName("willSave")]
    public bool? WillSave { get; set; }

    [JsonPropertyName("willSaveWaitUntil")]
    public bool? WillSaveWaitUntil { get; set; }

    [JsonPropertyName("save")]
    public SaveOptions? Save { get; set; }
}

/// <summary>
/// Text document sync kind.
/// </summary>
public enum TextDocumentSyncKind
{
    None = 0,
    Full = 1,
    Incremental = 2
}

/// <summary>
/// Save options.
/// </summary>
public class SaveOptions
{
    [JsonPropertyName("includeText")]
    public bool? IncludeText { get; set; }
}

/// <summary>
/// Completion options.
/// </summary>
public class CompletionOptions
{
    [JsonPropertyName("triggerCharacters")]
    public List<string>? TriggerCharacters { get; set; }

    [JsonPropertyName("resolveProvider")]
    public bool? ResolveProvider { get; set; }
}

/// <summary>
/// Server info.
/// </summary>
public class ServerInfo
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("version")]
    public string? Version { get; set; }
}
