// Copyright (c) IronDart Contributors. All rights reserved.
// Licensed under the MIT License.

using System.Diagnostics;
using System.Text;

namespace IronDart.Sdk;

/// <summary>
/// Provides methods to invoke the Dart SDK's Common Front-End (CFE) to compile
/// Dart source code to Kernel binary format (.dill files).
/// </summary>
public class DartCompilerFrontEnd
{
    private readonly DartSdkInfo _sdk;
    private readonly CFEOptions _options;

    public DartCompilerFrontEnd(DartSdkInfo sdk, CFEOptions? options = null)
    {
        _sdk = sdk ?? throw new ArgumentNullException(nameof(sdk));
        _options = options ?? new CFEOptions();
    }

    /// <summary>
    /// Compiles a Dart source file to Kernel binary format.
    /// </summary>
    /// <param name="sourceFile">Path to the main Dart source file.</param>
    /// <param name="outputFile">Path where the .dill file will be written.</param>
    /// <returns>Compilation result with success status and any errors.</returns>
    public async Task<CFEResult> CompileToKernelAsync(string sourceFile, string? outputFile = null)
    {
        if (!File.Exists(sourceFile))
        {
            return CFEResult.Failure($"Source file not found: {sourceFile}");
        }

        outputFile ??= Path.ChangeExtension(sourceFile, ".dill");
        var outputDir = Path.GetDirectoryName(outputFile);
        if (!string.IsNullOrEmpty(outputDir) && !Directory.Exists(outputDir))
        {
            Directory.CreateDirectory(outputDir);
        }

        var args = BuildCompileKernelArgs(sourceFile, outputFile);
        
        return await RunDartCommandAsync("compile", args);
    }

    /// <summary>
    /// Compiles Dart source code from a string to Kernel binary format.
    /// </summary>
    /// <param name="sourceCode">The Dart source code.</param>
    /// <param name="outputFile">Path where the .dill file will be written.</param>
    /// <returns>Compilation result with success status and any errors.</returns>
    public async Task<CFEResult> CompileSourceToKernelAsync(string sourceCode, string? outputFile = null)
    {
        var tempFile = Path.Combine(Path.GetTempPath(), $"irondart_{Guid.NewGuid():N}.dart");
        outputFile ??= Path.ChangeExtension(tempFile, ".dill");

        try
        {
            await File.WriteAllTextAsync(tempFile, sourceCode);
            return await CompileToKernelAsync(tempFile, outputFile);
        }
        finally
        {
            if (File.Exists(tempFile))
            {
                try { File.Delete(tempFile); } catch { /* ignore cleanup errors */ }
            }
        }
    }

    /// <summary>
    /// Generates a platform .dill file containing the Dart SDK libraries
    /// compiled for IronDart.
    /// </summary>
    /// <param name="outputFile">Path where the platform .dill will be written.</param>
    /// <param name="libraries">Optional list of libraries to include. If null, includes all.</param>
    /// <returns>Compilation result.</returns>
    public async Task<CFEResult> GeneratePlatformDillAsync(string outputFile, IEnumerable<string>? libraries = null)
    {
        // The platform .dill contains all SDK libraries compiled together
        // This is used as the "platform" when compiling user code
        
        var librariesSpec = _sdk.GetLibrariesJson();
        if (librariesSpec == null)
        {
            return CFEResult.Failure("Could not find libraries.json in SDK");
        }

        // Use the compile_platform tool from the SDK
        // This tool is in pkg/front_end/tool/compile_platform.dart
        if (_sdk.PackagePath == null)
        {
            return CFEResult.Failure("SDK package path is not available");
        }
        var compilePlatformScript = Path.Combine(_sdk.PackagePath, "front_end", "tool", "compile_platform.dart");
        
        if (!File.Exists(compilePlatformScript))
        {
            // Fall back to alternative approach using dart compile kernel
            return await GeneratePlatformDillAlternativeAsync(outputFile, libraries);
        }

        var args = new List<string>
        {
            compilePlatformScript,
            "--nnbd-strong",
            "--target=vm",
            librariesSpec,
            outputFile,
            Path.ChangeExtension(outputFile, ".outline.dill")
        };

        return await RunDartCommandAsync("run", args);
    }

    /// <summary>
    /// Analyzes a Dart file for errors without generating output.
    /// </summary>
    /// <param name="sourceFile">Path to the Dart source file.</param>
    /// <returns>Analysis result with any diagnostics.</returns>
    public async Task<CFEResult> AnalyzeAsync(string sourceFile)
    {
        if (!File.Exists(sourceFile))
        {
            return CFEResult.Failure($"Source file not found: {sourceFile}");
        }

        var args = new List<string> { sourceFile };
        return await RunDartCommandAsync("analyze", args);
    }

    /// <summary>
    /// Gets information about a Dart package.
    /// </summary>
    /// <param name="packagePath">Path to the package directory containing pubspec.yaml.</param>
    /// <returns>Package information or null if not a valid package.</returns>
    public async Task<PackageInfo?> GetPackageInfoAsync(string packagePath)
    {
        var pubspecPath = Path.Combine(packagePath, "pubspec.yaml");
        if (!File.Exists(pubspecPath))
            return null;

        var result = await RunDartCommandAsync("pub", new[] { "deps", "--json" }, packagePath);
        if (!result.Success)
            return null;

        // Parse the JSON output to get package info
        // For now, return basic info
        return new PackageInfo
        {
            Path = packagePath,
            HasPubspec = true
        };
    }

    /// <summary>
    /// Runs 'pub get' to resolve dependencies for a package.
    /// </summary>
    /// <param name="packagePath">Path to the package directory.</param>
    /// <returns>Result of the pub get command.</returns>
    public async Task<CFEResult> PubGetAsync(string packagePath)
    {
        return await RunDartCommandAsync("pub", new[] { "get" }, packagePath);
    }

    private List<string> BuildCompileKernelArgs(string sourceFile, string outputFile)
    {
        var args = new List<string>
        {
            "kernel",
            sourceFile,
            "-o", outputFile
        };

        if (_options.EnableAsserts)
        {
            args.Insert(0, "--enable-asserts");
        }

        if (_options.Verbose)
        {
            args.Add("--verbose");
        }

        if (_options.SoundNullSafety)
        {
            args.Add("--sound-null-safety");
        }

        foreach (var define in _options.Defines)
        {
            args.Add($"-D{define.Key}={define.Value}");
        }

        if (_options.PackagesFile != null)
        {
            args.Add("--packages");
            args.Add(_options.PackagesFile);
        }

        return args;
    }

    private async Task<CFEResult> GeneratePlatformDillAlternativeAsync(string outputFile, IEnumerable<string>? libraries)
    {
        // Alternative approach: compile a minimal Dart file that imports all SDK libraries
        var imports = new StringBuilder();
        var targetLibraries = libraries?.ToList() ?? _sdk.GetAvailableLibraries().ToList();

        foreach (var lib in targetLibraries)
        {
            imports.AppendLine($"import 'dart:{lib}';");
        }

        imports.AppendLine("void main() {}");

        return await CompileSourceToKernelAsync(imports.ToString(), outputFile);
    }

    private async Task<CFEResult> RunDartCommandAsync(string command, IEnumerable<string> args, string? workingDirectory = null)
    {
        var process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = _sdk.DartExecutable,
                Arguments = $"{command} {string.Join(" ", args.Select(EscapeArgument))}",
                WorkingDirectory = workingDirectory ?? Directory.GetCurrentDirectory(),
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8
            }
        };

        var stdout = new StringBuilder();
        var stderr = new StringBuilder();

        process.OutputDataReceived += (_, e) =>
        {
            if (e.Data != null)
                stdout.AppendLine(e.Data);
        };

        process.ErrorDataReceived += (_, e) =>
        {
            if (e.Data != null)
                stderr.AppendLine(e.Data);
        };

        try
        {
            process.Start();
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();

            var timeoutMs = _options.TimeoutSeconds * 1000;
            var completed = await Task.Run(() => process.WaitForExit(timeoutMs));

            if (!completed)
            {
                process.Kill();
                return CFEResult.Failure("Compilation timed out");
            }

            var exitCode = process.ExitCode;
            var output = stdout.ToString();
            var errors = stderr.ToString();

            if (exitCode == 0)
            {
                return CFEResult.Succeeded(output, errors);
            }
            else
            {
                return CFEResult.Failure(errors, output, exitCode);
            }
        }
        catch (Exception ex)
        {
            return CFEResult.Failure($"Failed to run Dart: {ex.Message}");
        }
    }

    private static string EscapeArgument(string arg)
    {
        if (arg.Contains(' ') && !arg.StartsWith('"'))
        {
            return $"\"{arg}\"";
        }
        return arg;
    }
}

/// <summary>
/// Options for the CFE compiler.
/// </summary>
public class CFEOptions
{
    /// <summary>
    /// Enable assert statements in compiled code.
    /// </summary>
    public bool EnableAsserts { get; set; } = true;

    /// <summary>
    /// Enable verbose output from the compiler.
    /// </summary>
    public bool Verbose { get; set; }

    /// <summary>
    /// Use sound null safety mode.
    /// </summary>
    public bool SoundNullSafety { get; set; } = true;

    /// <summary>
    /// Compile-time defines (-Dkey=value).
    /// </summary>
    public Dictionary<string, string> Defines { get; set; } = new();

    /// <summary>
    /// Path to a .packages or package_config.json file.
    /// </summary>
    public string? PackagesFile { get; set; }

    /// <summary>
    /// Timeout in seconds for compilation.
    /// </summary>
    public int TimeoutSeconds { get; set; } = 120;
}

/// <summary>
/// Result of a CFE compilation or analysis.
/// </summary>
public class CFEResult
{
    public bool Success { get; private init; }
    public string Output { get; private init; } = "";
    public string Errors { get; private init; } = "";
    public int ExitCode { get; private init; }
    public List<Diagnostic> Diagnostics { get; private init; } = new();

    public static CFEResult Succeeded(string output = "", string warnings = "")
    {
        var diagnostics = ParseDiagnostics(warnings);
        return new CFEResult
        {
            Success = true,
            Output = output,
            Errors = warnings,
            ExitCode = 0,
            Diagnostics = diagnostics
        };
    }

    public static CFEResult Failure(string errors, string output = "", int exitCode = 1)
    {
        var diagnostics = ParseDiagnostics(errors);
        return new CFEResult
        {
            Success = false,
            Output = output,
            Errors = errors,
            ExitCode = exitCode,
            Diagnostics = diagnostics
        };
    }

    private static List<Diagnostic> ParseDiagnostics(string text)
    {
        var diagnostics = new List<Diagnostic>();
        if (string.IsNullOrEmpty(text))
            return diagnostics;

        // Parse Dart analyzer output format:
        // file.dart:10:5: Error: message
        var lines = text.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        foreach (var line in lines)
        {
            var diagnostic = Diagnostic.TryParse(line);
            if (diagnostic != null)
            {
                diagnostics.Add(diagnostic);
            }
        }

        return diagnostics;
    }
}

/// <summary>
/// A diagnostic message from the compiler.
/// </summary>
public class Diagnostic
{
    public string? FilePath { get; set; }
    public int Line { get; set; }
    public int Column { get; set; }
    public DiagnosticSeverity Severity { get; set; }
    public string Message { get; set; } = "";
    public string Raw { get; set; } = "";

    public static Diagnostic? TryParse(string line)
    {
        // Format: file.dart:10:5: severity: message
        var parts = line.Split(':', 5);
        if (parts.Length < 5)
            return null;

        // Handle Windows paths with drive letter (C:)
        int fileEnd = 0;
        if (parts.Length > 1 && parts[0].Length == 1 && char.IsLetter(parts[0][0]))
        {
            // Windows path like C:\path\file.dart:10:5: ...
            fileEnd = 1;
        }

        var filePath = fileEnd == 1 ? $"{parts[0]}:{parts[1]}" : parts[0];
        var lineOffset = fileEnd;

        if (!int.TryParse(parts[lineOffset + 1], out var lineNum))
            return null;
        if (!int.TryParse(parts[lineOffset + 2], out var column))
            return null;

        var severityStr = parts[lineOffset + 3].Trim().ToLowerInvariant();
        var severity = severityStr switch
        {
            "error" => DiagnosticSeverity.Error,
            "warning" => DiagnosticSeverity.Warning,
            "info" => DiagnosticSeverity.Info,
            "hint" => DiagnosticSeverity.Hint,
            _ => DiagnosticSeverity.Info
        };

        var message = parts.Length > lineOffset + 4 ? parts[lineOffset + 4].Trim() : "";

        return new Diagnostic
        {
            FilePath = filePath,
            Line = lineNum,
            Column = column,
            Severity = severity,
            Message = message,
            Raw = line
        };
    }

    public override string ToString() => Raw;
}

public enum DiagnosticSeverity
{
    Hint,
    Info,
    Warning,
    Error
}

/// <summary>
/// Basic information about a Dart package.
/// </summary>
public class PackageInfo
{
    public string Path { get; set; } = "";
    public string? Name { get; set; }
    public string? Version { get; set; }
    public bool HasPubspec { get; set; }
    public List<string> Dependencies { get; set; } = new();
}
