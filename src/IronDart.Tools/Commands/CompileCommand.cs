// Copyright (c) IronDart Contributors. All rights reserved.
// Licensed under the MIT License.

using IronDart.Hosting;

namespace IronDart.Tools.Commands;

/// <summary>
/// Command to compile Dart programs to .NET assemblies.
/// </summary>
public class CompileCommand : CommandBase
{
    public override string Name => "compile";
    public override string Description => "Compile a Dart Kernel file to a .NET assembly.";
    public override string Usage => "compile <file.dill> [options]";

    public override int Execute(string[] args)
    {
        var options = ParseOptions(args, out var positionalArgs);

        if (positionalArgs.Count == 0)
        {
            WriteError("No input file specified.");
            PrintHelp();
            return 1;
        }

        var inputFile = positionalArgs[0];

        if (!File.Exists(inputFile))
        {
            WriteError($"File not found: {inputFile}");
            return 1;
        }

        var outputFile = GetOption(options, "o", GetOption(options, "output", Path.ChangeExtension(inputFile, ".dll")));
        var debug = HasFlag(options, "d", "debug");
        var verbose = HasFlag(options, "v", "verbose");
        var optimize = !HasFlag(options, "no-optimize");

        try
        {
            if (verbose)
            {
                WriteInfo($"Compiling: {inputFile}");
                WriteInfo($"Output: {outputFile}");
                WriteInfo($"Debug: {debug}");
                WriteInfo($"Optimize: {optimize}");
            }

            using var engine = new DartEngine(new DartEngineOptions
            {
                Debug = debug,
                Optimize = optimize
            });

            var assembly = engine.CompileFromKernel(inputFile);

            WriteSuccess($"✓ Compiled {inputFile}");
            WriteInfo($"  Assembly: {assembly.FullName}");
            WriteInfo($"  Types: {assembly.GetTypes().Length}");
            
            // Note: Actually saving assemblies to disk requires AssemblyBuilder.Save 
            // which is only available in .NET Framework, not .NET Core/5+
            // For now we indicate what would be saved
            WriteWarning("Assembly saving to disk requires additional implementation.");
            WriteInfo($"  Would save to: {outputFile}");

            return 0;
        }
        catch (DartCompilationException ex)
        {
            WriteError($"Compilation failed: {ex.Message}");
            return 1;
        }
        catch (Exception ex)
        {
            WriteError($"Error: {ex.Message}");
            if (debug)
            {
                Console.Error.WriteLine(ex.StackTrace);
            }
            return 1;
        }
    }

    public override void PrintHelp()
    {
        Console.WriteLine(@"Usage: irondart compile <file.dill> [options]

Compile a Dart Kernel file to a .NET assembly.

Arguments:
  file.dill             The Dart Kernel file to compile

Options:
  -o, --output <file>   Output file path (default: input with .dll extension)
  -d, --debug           Include debug information
  --no-optimize         Disable optimizations
  -v, --verbose         Verbose output

Output Formats:
  .dll                  .NET class library (default)
  .exe                  .NET executable (when main() exists)

Examples:
  irondart compile hello.dill
  irondart compile hello.dill -o hello.dll
  irondart compile hello.dill --debug -v
");
    }
}
