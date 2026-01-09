// Copyright (c) IronDart Contributors. All rights reserved.
// Licensed under the MIT License.

using System.Text;
using System.Text.Json;
using IronDart.Tools.Lsp;

namespace IronDart.Tools.Commands;

/// <summary>
/// Command to run the Dart Language Server.
/// </summary>
public class LspCommand : CommandBase
{
    public override string Name => "lsp";
    public override string Description => "Run the Dart language server (LSP)";
    public override string Usage => "lsp [--stdio]";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
    };

    public override int Execute(string[] args)
    {
        var options = ParseOptions(args, out var positionalArgs);

        if (HasFlag(options, "help", "h"))
        {
            PrintHelp();
            return 0;
        }

        var server = new DartLanguageServer();

        Console.Error.WriteLine("IronDart Language Server starting...");

        // Run the LSP server on stdio
        RunStdioServer(server);

        return 0;
    }

    private void RunStdioServer(DartLanguageServer server)
    {
        using var stdin = Console.OpenStandardInput();
        using var stdout = Console.OpenStandardOutput();
        using var reader = new StreamReader(stdin, Encoding.UTF8);
        using var writer = new StreamWriter(stdout, new UTF8Encoding(false)) { AutoFlush = true };

        while (true)
        {
            try
            {
                // Read headers
                var contentLength = 0;
                string? line;
                while ((line = reader.ReadLine()) != null && line.Length > 0)
                {
                    if (line.StartsWith("Content-Length:", StringComparison.OrdinalIgnoreCase))
                    {
                        contentLength = int.Parse(line["Content-Length:".Length..].Trim());
                    }
                }

                if (contentLength == 0)
                {
                    continue;
                }

                // Read content
                var buffer = new char[contentLength];
                var read = 0;
                while (read < contentLength)
                {
                    var charsRead = reader.Read(buffer, read, contentLength - read);
                    if (charsRead == 0) break;
                    read += charsRead;
                }

                var content = new string(buffer, 0, read);

                // Parse JSON-RPC message
                var message = JsonSerializer.Deserialize<JsonElement>(content, JsonOptions);

                // Check if it's a request or notification
                var hasId = message.TryGetProperty("id", out var idProp);
                var method = message.GetProperty("method").GetString() ?? "";

                if (hasId)
                {
                    // It's a request
                    var request = new JsonRpcRequest
                    {
                        Id = idProp.ValueKind == JsonValueKind.Number ? idProp.GetInt32() : null,
                        Method = method
                    };
                    if (message.TryGetProperty("params", out var paramsProp))
                    {
                        request.Params = paramsProp;
                    }

                    var response = server.ProcessRequest(request);
                    if (response != null)
                    {
                        SendMessage(writer, response);
                    }
                }
                else
                {
                    // It's a notification
                    var notification = new JsonRpcNotification
                    {
                        Method = method
                    };
                    if (message.TryGetProperty("params", out var paramsProp))
                    {
                        notification.Params = paramsProp;
                    }

                    server.ProcessNotification(notification);
                }
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Error processing message: {ex.Message}");
            }
        }
    }

    private void SendMessage(StreamWriter writer, JsonRpcResponse response)
    {
        var json = JsonSerializer.Serialize(response, JsonOptions);
        var content = $"Content-Length: {Encoding.UTF8.GetByteCount(json)}\r\n\r\n{json}";
        writer.Write(content);
    }

    public override void PrintHelp()
    {
        base.PrintHelp();
        Console.WriteLine();
        Console.WriteLine("Options:");
        Console.WriteLine("  --stdio         Use standard input/output for communication (default)");
        Console.WriteLine();
        Console.WriteLine("The language server implements the Language Server Protocol (LSP)");
        Console.WriteLine("and provides code completion, hover information, go-to-definition,");
        Console.WriteLine("and other IDE features for Dart code.");
    }
}
