using System.Reflection;
using IronDart.Backend;
using IronDart.Kernel;
using IronDart.Runtime.Core;

namespace IronDart.Hosting;

/// <summary>
/// Configuration options for the Dart engine.
/// </summary>
public class DartEngineOptions
{
    /// <summary>
    /// Path to the Dart SDK. If null, will try to auto-detect.
    /// </summary>
    public string? DartSdkPath { get; set; }

    /// <summary>
    /// Enable debug mode for compiled assemblies.
    /// </summary>
    public bool Debug { get; set; }

    /// <summary>
    /// Enable optimizations in generated code.
    /// </summary>
    public bool Optimize { get; set; } = true;

    /// <summary>
    /// Custom output writer for print() statements.
    /// </summary>
    public TextWriter? Output { get; set; }

    /// <summary>
    /// Custom error writer.
    /// </summary>
    public TextWriter? ErrorOutput { get; set; }
}

/// <summary>
/// The main entry point for embedding Dart in .NET applications.
/// Similar to IronPython's ScriptEngine.
/// </summary>
public class DartEngine : IDisposable
{
    private readonly DartEngineOptions _options;
    private readonly Dictionary<string, Assembly> _compiledAssemblies = new();
    private readonly DartCompiler _compiler;
    private bool _disposed;

    /// <summary>
    /// Creates a new Dart engine with default options.
    /// </summary>
    public DartEngine() : this(new DartEngineOptions())
    {
    }

    /// <summary>
    /// Creates a new Dart engine with the specified options.
    /// </summary>
    public DartEngine(DartEngineOptions options)
    {
        _options = options;
        _compiler = new DartCompiler(new CompilerOptions
        {
            OutputPath = Path.GetTempPath(),
            Debug = options.Debug,
            Optimize = options.Optimize
        });

        // Set up output redirection
        if (options.Output != null)
        {
            Print.SetOutput(options.Output);
        }
    }

    /// <summary>
    /// Creates a new Dart scope for variable sharing.
    /// </summary>
    public DartScope CreateScope()
    {
        return new DartScope(this);
    }

/// <summary>
/// Compiles a Dart file from its Kernel representation (.dill file).
/// </summary>
public Assembly CompileFromKernel(string dillPath)
{
    if (_compiledAssemblies.TryGetValue(dillPath, out var existing))
    {
        return existing;
    }

    using var stream = File.OpenRead(dillPath);
    var reader = new KernelReader();
    var component = reader.ReadComponent(stream);
    var assembly = _compiler.Compile(component);

    _compiledAssemblies[dillPath] = assembly;
    return assembly;
}    /// <summary>
    /// Compiles Dart source code. Requires the Dart SDK to be available.
    /// </summary>
    public Assembly CompileSource(string dartSource, string? sourcePath = null)
    {
        // First, compile to Kernel using the Dart SDK CFE
        var dillPath = CompileToKernel(dartSource, sourcePath);
        return CompileFromKernel(dillPath);
    }

    /// <summary>
    /// Executes the main function of a compiled assembly.
    /// </summary>
    public object? ExecuteMain(Assembly assembly, string[]? args = null)
    {
        var mainType = assembly.GetTypes()
            .FirstOrDefault(t => t.GetMethod("main", BindingFlags.Public | BindingFlags.Static) != null);

        if (mainType == null)
        {
            throw new InvalidOperationException("No main() function found in the compiled code.");
        }

        var mainMethod = mainType.GetMethod("main", BindingFlags.Public | BindingFlags.Static)!;
        var parameters = mainMethod.GetParameters();

        if (parameters.Length == 0)
        {
            return mainMethod.Invoke(null, null);
        }
        else if (parameters.Length == 1 && parameters[0].ParameterType == typeof(string[]))
        {
            return mainMethod.Invoke(null, new object?[] { args ?? Array.Empty<string>() });
        }
        else
        {
            throw new InvalidOperationException($"Unsupported main() signature: {mainMethod}");
        }
    }

    /// <summary>
    /// Compiles and runs Dart source code.
    /// </summary>
    public object? Execute(string dartSource, string[]? args = null)
    {
        var assembly = CompileSource(dartSource);
        return ExecuteMain(assembly, args);
    }

    /// <summary>
    /// Gets a type from a compiled assembly.
    /// </summary>
    public Type? GetType(Assembly assembly, string dartClassName)
    {
        return assembly.GetType(dartClassName);
    }

    /// <summary>
    /// Creates an instance of a Dart class.
    /// </summary>
    public object? CreateInstance(Assembly assembly, string dartClassName, params object?[] args)
    {
        var type = GetType(assembly, dartClassName);
        if (type == null)
        {
            throw new InvalidOperationException($"Type '{dartClassName}' not found in assembly.");
        }

        return Activator.CreateInstance(type, args);
    }

    /// <summary>
    /// Invokes a top-level function.
    /// </summary>
    public object? InvokeFunction(Assembly assembly, string functionName, params object?[] args)
    {
        // Top-level functions are compiled as static methods on a class
        foreach (var type in assembly.GetTypes())
        {
            var method = type.GetMethod(functionName, BindingFlags.Public | BindingFlags.Static);
            if (method != null)
            {
                return method.Invoke(null, args);
            }
        }

        throw new InvalidOperationException($"Function '{functionName}' not found in assembly.");
    }

    private string CompileToKernel(string dartSource, string? sourcePath)
    {
        var sdkPath = _options.DartSdkPath ?? FindDartSdk();
        if (sdkPath == null)
        {
            throw new InvalidOperationException(
                "Dart SDK not found. Please set DartEngineOptions.DartSdkPath or ensure 'dart' is in PATH.");
        }

        // Create temporary source file
        var tempPath = sourcePath ?? Path.Combine(Path.GetTempPath(), $"dart_{Guid.NewGuid():N}.dart");
        var dillPath = Path.ChangeExtension(tempPath, ".dill");

        try
        {
            if (sourcePath == null)
            {
                File.WriteAllText(tempPath, dartSource);
            }

            // Use Dart CFE to compile to Kernel
            var dartExe = Path.Combine(sdkPath, "bin", "dart");
            var process = new System.Diagnostics.Process
            {
                StartInfo = new System.Diagnostics.ProcessStartInfo
                {
                    FileName = dartExe,
                    Arguments = $"compile kernel \"{tempPath}\" -o \"{dillPath}\"",
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                }
            };

            process.Start();
            var output = process.StandardOutput.ReadToEnd();
            var error = process.StandardError.ReadToEnd();
            process.WaitForExit();

            if (process.ExitCode != 0)
            {
                throw new DartCompilationException($"Dart compilation failed:\n{error}\n{output}");
            }

            return dillPath;
        }
        finally
        {
            if (sourcePath == null && File.Exists(tempPath))
            {
                File.Delete(tempPath);
            }
        }
    }

    private static string? FindDartSdk()
    {
        // Check DART_SDK environment variable
        var dartSdk = Environment.GetEnvironmentVariable("DART_SDK");
        if (!string.IsNullOrEmpty(dartSdk) && Directory.Exists(dartSdk))
        {
            return dartSdk;
        }

        // Try to find dart in PATH
        var pathEnv = Environment.GetEnvironmentVariable("PATH");
        if (pathEnv != null)
        {
            var separator = OperatingSystem.IsWindows() ? ';' : ':';
            foreach (var path in pathEnv.Split(separator))
            {
                var dartExe = OperatingSystem.IsWindows()
                    ? Path.Combine(path, "dart.exe")
                    : Path.Combine(path, "dart");

                if (File.Exists(dartExe))
                {
                    // Return the SDK path (parent of bin directory)
                    return Directory.GetParent(path)?.FullName;
                }
            }
        }

        // Check common installation paths
        string[] commonPaths = OperatingSystem.IsWindows()
            ? new[] { @"C:\tools\dart-sdk", @"C:\Program Files\Dart\dart-sdk" }
            : OperatingSystem.IsMacOS()
                ? new[] { "/usr/local/opt/dart/libexec", "/opt/homebrew/opt/dart/libexec" }
                : new[] { "/usr/lib/dart", "/opt/dart-sdk" };

        foreach (var path in commonPaths)
        {
            if (Directory.Exists(path))
            {
                return path;
            }
        }

        return null;
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            _disposed = true;
            _compiledAssemblies.Clear();
        }
    }
}

/// <summary>
/// Exception thrown when Dart compilation fails.
/// </summary>
public class DartCompilationException : Exception
{
    public DartCompilationException(string message) : base(message) { }
    public DartCompilationException(string message, Exception inner) : base(message, inner) { }
}
