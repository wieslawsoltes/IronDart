// Copyright (c) IronDart Contributors. All rights reserved.
// Licensed under the MIT License.

using IronDart.Hosting;

namespace IronDart.Tools.Commands;

/// <summary>
/// Command to run Dart programs.
/// </summary>
public class RunCommand : CommandBase
{
    public override string Name => "run";
    public override string Description => "Run a Dart program from a compiled Kernel file (.dill) or source file (.dart).";
    public override string Usage => "run <file> [arguments]";

    public override int Execute(string[] args)
    {
        var options = ParseOptions(args, out var positionalArgs);

        if (positionalArgs.Count == 0)
        {
            WriteError("No input file specified.");
            PrintHelp();
            return 1;
        }

        var filePath = positionalArgs[0];
        var programArgs = positionalArgs.Skip(1).ToArray();

        if (!File.Exists(filePath))
        {
            WriteError($"File not found: {filePath}");
            return 1;
        }

        var debug = HasFlag(options, "d", "debug");
        var verbose = HasFlag(options, "v", "verbose");
        var observe = HasFlag(options, "observe");
        var enableAsserts = HasFlag(options, "enable-asserts");

        try
        {
            if (verbose)
            {
                WriteInfo($"Running: {filePath}");
                WriteInfo($"Arguments: [{string.Join(", ", programArgs)}]");
            }

            using var engine = new DartEngine(new DartEngineOptions 
            { 
                Debug = debug
            });

            if (filePath.EndsWith(".dill", StringComparison.OrdinalIgnoreCase))
            {
                var assembly = engine.CompileFromKernel(filePath);
                var result = engine.ExecuteMain(assembly, programArgs);
                return result is int exitCode ? exitCode : 0;
            }
            else if (filePath.EndsWith(".dart", StringComparison.OrdinalIgnoreCase))
            {
                // For .dart files, we'd need to compile via Dart SDK first
                WriteError("Direct .dart execution requires Dart SDK.");
                WriteInfo("Please compile to .dill first using: dart compile kernel <file.dart>");
                return 1;
            }
            else
            {
                WriteError($"Unsupported file type: {Path.GetExtension(filePath)}");
                return 1;
            }
        }
        catch (DartCompilationException ex)
        {
            WriteError($"Compilation error: {ex.Message}");
            return 1;
        }
        catch (Exception ex)
        {
            WriteError($"Runtime error: {ex.Message}");
            if (debug || Environment.GetEnvironmentVariable("IRONDART_DEBUG") != null)
            {
                Console.Error.WriteLine(ex.StackTrace);
            }
            return 1;
        }
    }

    public override void PrintHelp()
    {
        Console.WriteLine(@"Usage: irondart run <file> [options] [-- arguments]

Run a Dart program from a compiled Kernel file (.dill).

Arguments:
  file                  The Dart Kernel file (.dill) to run

Options:
  -d, --debug           Enable debug mode with additional output
  -v, --verbose         Verbose output
  --enable-asserts      Enable assert statements
  --observe             Enable observatory for debugging

Environment Variables:
  DART_SDK              Path to Dart SDK
  IRONDART_DEBUG        Enable debug output

Examples:
  irondart run hello.dill
  irondart run server.dill --enable-asserts -- --port 8080
  irondart run program.dill -v
");
    }
}
