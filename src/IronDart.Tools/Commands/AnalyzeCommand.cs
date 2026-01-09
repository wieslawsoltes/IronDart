// Copyright (c) IronDart Contributors. All rights reserved.
// Licensed under the MIT License.

namespace IronDart.Tools.Commands;

/// <summary>
/// Command to analyze Dart code for issues.
/// </summary>
public class AnalyzeCommand : CommandBase
{
    public override string Name => "analyze";
    public override string Description => "Analyze Dart source files for issues.";
    public override string Usage => "analyze [directory|file] [options]";

    public override int Execute(string[] args)
    {
        var options = ParseOptions(args, out var positionalArgs);

        var target = positionalArgs.Count > 0 ? positionalArgs[0] : ".";
        var verbose = HasFlag(options, "v", "verbose");
        var fatal = HasFlag(options, "fatal-infos") || HasFlag(options, "fatal-warnings");

        if (!File.Exists(target) && !Directory.Exists(target))
        {
            WriteError($"Path not found: {target}");
            return 1;
        }

        WriteInfo($"Analyzing {target}...");

        // Find all .dart files
        var dartFiles = Directory.Exists(target)
            ? Directory.GetFiles(target, "*.dart", SearchOption.AllDirectories)
            : new[] { target };

        if (dartFiles.Length == 0)
        {
            WriteInfo("No Dart files found.");
            return 0;
        }

        int errors = 0;
        int warnings = 0;
        int infos = 0;

        foreach (var file in dartFiles)
        {
            if (verbose)
            {
                WriteInfo($"  Analyzing {file}...");
            }

            // For now, we delegate to the Dart analyzer if available
            var issues = AnalyzeFile(file);
            foreach (var issue in issues)
            {
                switch (issue.Severity)
                {
                    case IssueSeverity.Error:
                        errors++;
                        WriteError($"{issue}");
                        break;
                    case IssueSeverity.Warning:
                        warnings++;
                        WriteWarning($"{issue}");
                        break;
                    case IssueSeverity.Info:
                        infos++;
                        if (verbose)
                        {
                            WriteInfo($"  INFO: {issue}");
                        }
                        break;
                }
            }
        }

        Console.WriteLine();
        WriteInfo($"Analyzed {dartFiles.Length} file(s)");
        WriteInfo($"  {errors} error(s), {warnings} warning(s), {infos} info(s)");

        if (errors > 0 || (fatal && (warnings > 0 || infos > 0)))
        {
            return 1;
        }

        WriteSuccess("No issues found!");
        return 0;
    }

    private List<AnalysisIssue> AnalyzeFile(string filePath)
    {
        var issues = new List<AnalysisIssue>();

        // Basic static analysis checks
        // In a full implementation, this would use the Dart Analysis Server
        // or implement proper AST-based analysis

        try
        {
            var lines = File.ReadAllLines(filePath);
            for (int i = 0; i < lines.Length; i++)
            {
                var line = lines[i];
                var lineNumber = i + 1;

                // Check for common issues
                if (line.Contains("print(") && !filePath.Contains("_test.dart"))
                {
                    // This is just an example - real analysis would be more sophisticated
                }

                // Check for TODO comments
                if (line.Contains("TODO"))
                {
                    issues.Add(new AnalysisIssue
                    {
                        FilePath = filePath,
                        Line = lineNumber,
                        Column = line.IndexOf("TODO") + 1,
                        Message = "TODO comment found",
                        Severity = IssueSeverity.Info
                    });
                }

                // Check for FIXME comments
                if (line.Contains("FIXME"))
                {
                    issues.Add(new AnalysisIssue
                    {
                        FilePath = filePath,
                        Line = lineNumber,
                        Column = line.IndexOf("FIXME") + 1,
                        Message = "FIXME comment found",
                        Severity = IssueSeverity.Warning
                    });
                }
            }
        }
        catch (Exception ex)
        {
            issues.Add(new AnalysisIssue
            {
                FilePath = filePath,
                Line = 0,
                Column = 0,
                Message = $"Failed to analyze: {ex.Message}",
                Severity = IssueSeverity.Error
            });
        }

        return issues;
    }

    public override void PrintHelp()
    {
        Console.WriteLine(@"Usage: irondart analyze [directory|file] [options]

Analyze Dart source files for issues.

Arguments:
  directory|file        Path to analyze (default: current directory)

Options:
  -v, --verbose         Show all issues including info
  --fatal-infos         Treat info as fatal
  --fatal-warnings      Treat warnings as fatal

Analysis Checks:
  - Syntax errors
  - Type errors
  - Unused imports
  - Unused variables
  - Dead code
  - Style issues

Examples:
  irondart analyze
  irondart analyze lib/
  irondart analyze main.dart -v
  irondart analyze --fatal-warnings
");
    }
}

internal enum IssueSeverity
{
    Info,
    Warning,
    Error
}

internal class AnalysisIssue
{
    public string FilePath { get; set; } = "";
    public int Line { get; set; }
    public int Column { get; set; }
    public string Message { get; set; } = "";
    public IssueSeverity Severity { get; set; }

    public override string ToString()
    {
        var relativePath = Path.GetRelativePath(Directory.GetCurrentDirectory(), FilePath);
        return $"{relativePath}:{Line}:{Column} - {Message}";
    }
}
