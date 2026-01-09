// Copyright (c) IronDart Contributors. All rights reserved.
// Licensed under the MIT License.

using System.Text;
using System.Text.RegularExpressions;

namespace IronDart.Tools.Commands;

/// <summary>
/// Command to format Dart source files.
/// </summary>
public class FormatCommand : CommandBase
{
    public override string Name => "format";
    public override string Description => "Format Dart source files.";
    public override string Usage => "format [file|directory] [options]";

    private const int DefaultLineLength = 80;

    public override int Execute(string[] args)
    {
        var options = ParseOptions(args, out var positionalArgs);

        var target = positionalArgs.Count > 0 ? positionalArgs[0] : ".";
        var dryRun = HasFlag(options, "n", "dry-run", "output-show");
        var setExitIfChanged = HasFlag(options, "set-exit-if-changed");
        var fix = HasFlag(options, "fix");
        var verbose = HasFlag(options, "v", "verbose");
        
        if (!int.TryParse(GetOption(options, "line-length", GetOption(options, "l", DefaultLineLength.ToString())), out var lineLength))
        {
            lineLength = DefaultLineLength;
        }

        if (!File.Exists(target) && !Directory.Exists(target))
        {
            WriteError($"Path not found: {target}");
            return 1;
        }

        // Find all .dart files
        var dartFiles = Directory.Exists(target)
            ? Directory.GetFiles(target, "*.dart", SearchOption.AllDirectories)
            : new[] { target };

        if (dartFiles.Length == 0)
        {
            WriteInfo("No Dart files found.");
            return 0;
        }

        int formatted = 0;
        int unchanged = 0;
        bool anyChanged = false;

        foreach (var file in dartFiles)
        {
            if (verbose)
            {
                WriteInfo($"Formatting {file}...");
            }

            var original = File.ReadAllText(file);
            var formatted_content = FormatDartCode(original, lineLength);

            if (original != formatted_content)
            {
                anyChanged = true;
                formatted++;

                if (dryRun)
                {
                    WriteInfo($"Would format: {file}");
                    if (verbose)
                    {
                        // Show diff
                        Console.WriteLine(formatted_content);
                    }
                }
                else
                {
                    File.WriteAllText(file, formatted_content);
                    WriteInfo($"Formatted: {file}");
                }
            }
            else
            {
                unchanged++;
                if (verbose)
                {
                    WriteInfo($"Unchanged: {file}");
                }
            }
        }

        Console.WriteLine();
        WriteInfo($"Formatted {formatted} file(s), {unchanged} unchanged.");

        if (setExitIfChanged && anyChanged)
        {
            return 1;
        }

        return 0;
    }

    private string FormatDartCode(string code, int lineLength)
    {
        // Basic Dart code formatting
        // In a full implementation, this would use dart_style or similar
        var lines = code.Split('\n');
        var result = new StringBuilder();
        int indentLevel = 0;
        bool inMultiLineString = false;
        bool inBlockComment = false;

        foreach (var rawLine in lines)
        {
            var line = rawLine.TrimEnd('\r');

            // Handle multi-line strings
            if (inMultiLineString)
            {
                result.AppendLine(line);
                if (line.Contains("'''") || line.Contains("\"\"\""))
                {
                    inMultiLineString = false;
                }
                continue;
            }

            // Handle block comments
            if (inBlockComment)
            {
                result.AppendLine(line);
                if (line.Contains("*/"))
                {
                    inBlockComment = false;
                }
                continue;
            }

            // Check for start of multi-line string or block comment
            if (line.Contains("'''") || line.Contains("\"\"\""))
            {
                var count = Regex.Matches(line, "'''|\"\"\"|\"\"\"").Count;
                if (count % 2 == 1)
                {
                    inMultiLineString = true;
                }
            }
            
            if (line.Contains("/*") && !line.Contains("*/"))
            {
                inBlockComment = true;
            }

            var trimmed = line.Trim();

            // Skip empty lines (preserve them)
            if (string.IsNullOrWhiteSpace(trimmed))
            {
                result.AppendLine();
                continue;
            }

            // Decrease indent for closing braces
            if (trimmed.StartsWith("}") || trimmed.StartsWith(")") || trimmed.StartsWith("]"))
            {
                indentLevel = Math.Max(0, indentLevel - 1);
            }

            // Apply indentation
            var indent = new string(' ', indentLevel * 2);
            var formattedLine = indent + trimmed;

            // Basic line wrapping for long lines
            if (formattedLine.Length > lineLength && !trimmed.StartsWith("//") && !trimmed.StartsWith("import"))
            {
                // Don't wrap - would need smarter logic for proper breaking points
            }

            result.AppendLine(formattedLine);

            // Increase indent for opening braces
            if (trimmed.EndsWith("{") || trimmed.EndsWith("(") || trimmed.EndsWith("["))
            {
                indentLevel++;
            }
            else if (trimmed.Contains("{") && !trimmed.Contains("}"))
            {
                indentLevel++;
            }
        }

        return result.ToString().TrimEnd() + "\n";
    }

    public override void PrintHelp()
    {
        Console.WriteLine(@"Usage: irondart format [file|directory] [options]

Format Dart source files.

Arguments:
  file|directory        Path to format (default: current directory)

Options:
  -n, --dry-run         Show what would be changed without modifying files
  --output-show         Same as --dry-run
  --set-exit-if-changed Exit with code 1 if any files were changed
  -l, --line-length N   Target line length (default: 80)
  --fix                 Apply fixes from dart fix
  -v, --verbose         Show all files being processed

Examples:
  irondart format
  irondart format lib/
  irondart format main.dart
  irondart format --dry-run
  irondart format -l 120
  irondart format --set-exit-if-changed
");
    }
}
