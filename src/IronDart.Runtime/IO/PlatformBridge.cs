// Copyright (c) IronDart Contributors. All rights reserved.
// Licensed under the MIT License.

using System.Runtime.InteropServices;

namespace IronDart.Runtime.IO;

/// <summary>
/// Native bridges for dart:io platform operations.
/// Provides platform information, environment variables, and system paths.
/// </summary>
public static class PlatformBridge
{
    #region Operating System Detection

    /// <summary>
    /// Gets whether the current platform is Linux.
    /// </summary>
    public static bool IsLinux => System.OperatingSystem.IsLinux();

    /// <summary>
    /// Gets whether the current platform is macOS.
    /// </summary>
    public static bool IsMacOS => System.OperatingSystem.IsMacOS();

    /// <summary>
    /// Gets whether the current platform is Windows.
    /// </summary>
    public static bool IsWindows => System.OperatingSystem.IsWindows();

    /// <summary>
    /// Gets whether the current platform is Android.
    /// </summary>
    public static bool IsAndroid => System.OperatingSystem.IsAndroid();

    /// <summary>
    /// Gets whether the current platform is iOS.
    /// </summary>
    public static bool IsIOS => System.OperatingSystem.IsIOS();

    /// <summary>
    /// Gets whether the current platform is Fuchsia (always false on .NET).
    /// </summary>
    public static bool IsFuchsia => false;

    #endregion

    #region Operating System Information

    /// <summary>
    /// Gets the operating system name (linux, macos, windows, android, ios).
    /// </summary>
    public static string OperatingSystem
    {
        get
        {
            if (System.OperatingSystem.IsLinux()) return "linux";
            if (System.OperatingSystem.IsMacOS()) return "macos";
            if (System.OperatingSystem.IsWindows()) return "windows";
            if (System.OperatingSystem.IsAndroid()) return "android";
            if (System.OperatingSystem.IsIOS()) return "ios";
            return "unknown";
        }
    }

    /// <summary>
    /// Gets the operating system version.
    /// </summary>
    public static string OperatingSystemVersion => Environment.OSVersion.VersionString;

    /// <summary>
    /// Gets the number of processors available to the process.
    /// </summary>
    public static int NumberOfProcessors => Environment.ProcessorCount;

    /// <summary>
    /// Gets the path separator for the current platform.
    /// </summary>
    public static string PathSeparator => Path.DirectorySeparatorChar.ToString();

    /// <summary>
    /// Gets the local hostname.
    /// </summary>
    public static string LocalHostname => Environment.MachineName;

    /// <summary>
    /// Gets the locale name.
    /// </summary>
    public static string LocaleName => System.Globalization.CultureInfo.CurrentCulture.Name;

    #endregion

    #region Environment Variables

    /// <summary>
    /// Gets an environment variable by name.
    /// </summary>
    public static string? GetEnvironment(string name) => Environment.GetEnvironmentVariable(name);

    /// <summary>
    /// Gets all environment variables as a dictionary.
    /// </summary>
    public static IDictionary<string, string> GetEnvironmentAll()
    {
        var result = new Dictionary<string, string>();
        foreach (System.Collections.DictionaryEntry entry in Environment.GetEnvironmentVariables())
        {
            if (entry.Key is string key && entry.Value is string value)
            {
                result[key] = value;
            }
        }
        return result;
    }

    /// <summary>
    /// Sets an environment variable.
    /// </summary>
    public static void SetEnvironment(string name, string value)
    {
        Environment.SetEnvironmentVariable(name, value);
    }

    /// <summary>
    /// Removes an environment variable.
    /// </summary>
    public static void UnsetEnvironment(string name)
    {
        Environment.SetEnvironmentVariable(name, null);
    }

    #endregion

    #region Executable Information

    /// <summary>
    /// Gets the path to the current executable.
    /// </summary>
    public static string? Executable => Environment.ProcessPath;

    /// <summary>
    /// Gets the resolved path to the current executable.
    /// </summary>
    public static string? ResolvedExecutable
    {
        get
        {
            var path = Environment.ProcessPath;
            if (path != null && File.Exists(path))
            {
                return Path.GetFullPath(path);
            }
            return path;
        }
    }

    /// <summary>
    /// Gets the command-line arguments (excluding the executable).
    /// </summary>
    public static IList<string> ExecutableArguments
    {
        get
        {
            var args = Environment.GetCommandLineArgs();
            return args.Length > 1 ? args[1..] : Array.Empty<string>();
        }
    }

    /// <summary>
    /// Gets the script being run (for Dart compatibility, returns null in .NET).
    /// </summary>
    public static string? Script => null;

    /// <summary>
    /// Gets the package configuration (for Dart compatibility, returns null in .NET).
    /// </summary>
    public static string? PackageConfig => null;

    #endregion

    #region Version Information

    /// <summary>
    /// Gets the version of the runtime.
    /// </summary>
    public static string Version => RuntimeInformation.FrameworkDescription;

    #endregion

    #region Standard I/O

    /// <summary>
    /// Gets whether stdin is connected to a terminal.
    /// </summary>
    public static bool StdinSupportsAnsi
    {
        get
        {
            try
            {
                return !Console.IsInputRedirected;
            }
            catch
            {
                return false;
            }
        }
    }

    /// <summary>
    /// Gets whether stdout is connected to a terminal.
    /// </summary>
    public static bool StdoutSupportsAnsi
    {
        get
        {
            try
            {
                return !Console.IsOutputRedirected;
            }
            catch
            {
                return false;
            }
        }
    }

    /// <summary>
    /// Gets whether stderr is connected to a terminal.
    /// </summary>
    public static bool StderrSupportsAnsi
    {
        get
        {
            try
            {
                return !Console.IsErrorRedirected;
            }
            catch
            {
                return false;
            }
        }
    }

    /// <summary>
    /// Gets the terminal columns (width).
    /// </summary>
    public static int TerminalColumns
    {
        get
        {
            try
            {
                return Console.WindowWidth;
            }
            catch
            {
                return 80;
            }
        }
    }

    /// <summary>
    /// Gets the terminal lines (height).
    /// </summary>
    public static int TerminalLines
    {
        get
        {
            try
            {
                return Console.WindowHeight;
            }
            catch
            {
                return 24;
            }
        }
    }

    #endregion

    #region stdin/stdout/stderr Access

    /// <summary>
    /// Reads a line from stdin.
    /// </summary>
    public static string? ReadLine() => Console.ReadLine();

    /// <summary>
    /// Reads a line from stdin asynchronously.
    /// </summary>
    public static Task<string?> ReadLineAsync() => Console.In.ReadLineAsync();

    /// <summary>
    /// Writes to stdout.
    /// </summary>
    public static void Write(object? value) => Console.Write(value);

    /// <summary>
    /// Writes a line to stdout.
    /// </summary>
    public static void WriteLine(object? value = null) => Console.WriteLine(value);

    /// <summary>
    /// Writes to stderr.
    /// </summary>
    public static void WriteError(object? value) => Console.Error.Write(value);

    /// <summary>
    /// Writes a line to stderr.
    /// </summary>
    public static void WriteErrorLine(object? value = null) => Console.Error.WriteLine(value);

    #endregion

    #region Exit

    /// <summary>
    /// Exits the process with the specified exit code.
    /// </summary>
    public static void Exit(int code) => Environment.Exit(code);

    /// <summary>
    /// Gets or sets the exit code.
    /// </summary>
    public static int ExitCode
    {
        get => Environment.ExitCode;
        set => Environment.ExitCode = value;
    }

    #endregion
}
