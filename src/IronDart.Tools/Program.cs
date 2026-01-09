// Copyright (c) IronDart Contributors. All rights reserved.
// Licensed under the MIT License.

using IronDart.Hosting;
using IronDart.Tools.Commands;

namespace IronDart.Tools;

/// <summary>
/// Main entry point for the IronDart command-line tool.
/// </summary>
public class Program
{
    // Available commands
    private static readonly Dictionary<string, CommandBase> Commands = new(StringComparer.OrdinalIgnoreCase)
    {
        { "run", new RunCommand() },
        { "compile", new CompileCommand() },
        { "analyze", new AnalyzeCommand() },
        { "format", new FormatCommand() },
        { "test", new TestCommand() },
        { "pub", new PubCommand() },
        { "lsp", new LspCommand() },
        { "version", new VersionCommand() }
    };

    private static int Main(string[] args)
    {
        if (args.Length == 0)
        {
            PrintUsage();
            return 0;
        }

        var command = args[0].ToLowerInvariant();

        // Handle help command
        if (command is "help" or "--help" or "-h")
        {
            return HelpCommand(args.Skip(1).ToArray());
        }

        // Handle direct .dill file execution
        if (File.Exists(args[0]) && args[0].EndsWith(".dill"))
        {
            return Commands["run"].Execute(args);
        }

        // Look up command
        if (Commands.TryGetValue(command, out var cmd))
        {
            return cmd.Execute(args.Skip(1).ToArray());
        }

        return UnknownCommand(command);
    }

    private static int HelpCommand(string[] args)
    {
        if (args.Length > 0)
        {
            var commandName = args[0].ToLowerInvariant();
            if (Commands.TryGetValue(commandName, out var cmd))
            {
                cmd.PrintHelp();
                return 0;
            }
        }

        PrintUsage();
        return 0;
    }

    private static int UnknownCommand(string command)
    {
        Console.Error.WriteLine($"Error: Unknown command '{command}'");
        Console.Error.WriteLine("Run 'irondart help' for usage information.");
        return 1;
    }

    private static void PrintUsage()
    {
        Console.WriteLine(@"IronDart - Dart language running on .NET CLR

Usage: irondart <command> [arguments]

Available commands:
  run       Run a compiled Dart Kernel file (.dill)
  compile   Compile a Dart Kernel file to a .NET assembly
  analyze   Analyze Dart code for potential issues
  format    Format Dart source files
  test      Run tests in a Dart package
  pub       Manage Dart packages
  lsp       Run the Dart language server (LSP)
  version   Print version information
  help      Show help for a command

Run 'irondart help <command>' for more information about a command.

Examples:
  irondart run program.dill
  irondart compile program.dill -o program.dll
  irondart analyze lib/
  irondart format lib/
  irondart pub get
  irondart test
");
    }
}
