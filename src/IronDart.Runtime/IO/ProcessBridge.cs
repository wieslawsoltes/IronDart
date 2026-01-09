// Copyright (c) IronDart Contributors. All rights reserved.
// Licensed under the MIT License.

using System.Diagnostics;
using System.Text;

namespace IronDart.Runtime.IO;

/// <summary>
/// Native bridges for dart:io process operations.
/// Provides process spawning, I/O redirection, and process management.
/// </summary>
public static class ProcessBridge
{
    #region Process Start

    /// <summary>
    /// Starts a process and returns immediately.
    /// </summary>
    public static DartProcess Start(
        string executable,
        IEnumerable<string>? arguments = null,
        string? workingDirectory = null,
        IDictionary<string, string>? environment = null,
        bool runInShell = false,
        ProcessStartMode mode = ProcessStartMode.Normal)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = executable,
            WorkingDirectory = workingDirectory ?? Directory.GetCurrentDirectory(),
            UseShellExecute = false,
            CreateNoWindow = mode == ProcessStartMode.Detached || mode == ProcessStartMode.DetachedWithStdio
        };

        if (arguments != null)
        {
            foreach (var arg in arguments)
            {
                startInfo.ArgumentList.Add(arg);
            }
        }

        if (environment != null)
        {
            foreach (var kvp in environment)
            {
                startInfo.Environment[kvp.Key] = kvp.Value;
            }
        }

        if (runInShell)
        {
            startInfo.UseShellExecute = true;
        }
        else
        {
            startInfo.RedirectStandardInput = mode != ProcessStartMode.Detached;
            startInfo.RedirectStandardOutput = mode != ProcessStartMode.Detached;
            startInfo.RedirectStandardError = mode != ProcessStartMode.Detached;
        }

        var process = Process.Start(startInfo);
        if (process == null)
        {
            throw new InvalidOperationException($"Failed to start process: {executable}");
        }

        return new DartProcess(process, mode);
    }

    /// <summary>
    /// Starts a process asynchronously.
    /// </summary>
    public static Task<DartProcess> StartAsync(
        string executable,
        IEnumerable<string>? arguments = null,
        string? workingDirectory = null,
        IDictionary<string, string>? environment = null,
        bool runInShell = false,
        ProcessStartMode mode = ProcessStartMode.Normal)
    {
        return Task.FromResult(Start(executable, arguments, workingDirectory, environment, runInShell, mode));
    }

    #endregion

    #region Process Run

    /// <summary>
    /// Runs a process and waits for it to complete.
    /// </summary>
    public static ProcessResult Run(
        string executable,
        IEnumerable<string>? arguments = null,
        string? workingDirectory = null,
        IDictionary<string, string>? environment = null,
        bool runInShell = false,
        Encoding? stdoutEncoding = null,
        Encoding? stderrEncoding = null)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = executable,
            WorkingDirectory = workingDirectory ?? Directory.GetCurrentDirectory(),
            UseShellExecute = runInShell,
            RedirectStandardOutput = !runInShell,
            RedirectStandardError = !runInShell
        };

        if (arguments != null)
        {
            foreach (var arg in arguments)
            {
                startInfo.ArgumentList.Add(arg);
            }
        }

        if (environment != null)
        {
            foreach (var kvp in environment)
            {
                startInfo.Environment[kvp.Key] = kvp.Value;
            }
        }

        using var process = Process.Start(startInfo);
        if (process == null)
        {
            throw new InvalidOperationException($"Failed to start process: {executable}");
        }

        string stdout = "";
        string stderr = "";

        if (!runInShell)
        {
            stdout = process.StandardOutput.ReadToEnd();
            stderr = process.StandardError.ReadToEnd();
        }

        process.WaitForExit();

        return new ProcessResult(process.ExitCode, stdout, stderr, process.Id);
    }

    /// <summary>
    /// Runs a process asynchronously and waits for it to complete.
    /// </summary>
    public static async Task<ProcessResult> RunAsync(
        string executable,
        IEnumerable<string>? arguments = null,
        string? workingDirectory = null,
        IDictionary<string, string>? environment = null,
        bool runInShell = false,
        Encoding? stdoutEncoding = null,
        Encoding? stderrEncoding = null)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = executable,
            WorkingDirectory = workingDirectory ?? Directory.GetCurrentDirectory(),
            UseShellExecute = runInShell,
            RedirectStandardOutput = !runInShell,
            RedirectStandardError = !runInShell
        };

        if (arguments != null)
        {
            foreach (var arg in arguments)
            {
                startInfo.ArgumentList.Add(arg);
            }
        }

        if (environment != null)
        {
            foreach (var kvp in environment)
            {
                startInfo.Environment[kvp.Key] = kvp.Value;
            }
        }

        using var process = Process.Start(startInfo);
        if (process == null)
        {
            throw new InvalidOperationException($"Failed to start process: {executable}");
        }

        string stdout = "";
        string stderr = "";

        if (!runInShell)
        {
            var stdoutTask = process.StandardOutput.ReadToEndAsync();
            var stderrTask = process.StandardError.ReadToEndAsync();
            await Task.WhenAll(stdoutTask, stderrTask);
            stdout = stdoutTask.Result;
            stderr = stderrTask.Result;
        }

        await process.WaitForExitAsync();

        return new ProcessResult(process.ExitCode, stdout, stderr, process.Id);
    }

    #endregion

    #region Process Query

    /// <summary>
    /// Gets the current process ID.
    /// </summary>
    public static int CurrentPid => Environment.ProcessId;

    /// <summary>
    /// Sends a signal to a process.
    /// </summary>
    public static bool Kill(int pid, ProcessSignal signal = ProcessSignal.Sigterm)
    {
        try
        {
            var process = Process.GetProcessById(pid);
            if (signal == ProcessSignal.Sigkill)
            {
                process.Kill(true);
            }
            else
            {
                process.Kill();
            }
            return true;
        }
        catch (ArgumentException)
        {
            // Process not found
            return false;
        }
        catch (InvalidOperationException)
        {
            // Process has already exited
            return false;
        }
    }

    #endregion
}

/// <summary>
/// Process start mode.
/// </summary>
public enum ProcessStartMode
{
    /// <summary>
    /// Normal process with stdio connected.
    /// </summary>
    Normal,

    /// <summary>
    /// Detached process without stdio.
    /// </summary>
    Detached,

    /// <summary>
    /// Detached process with stdio.
    /// </summary>
    DetachedWithStdio,

    /// <summary>
    /// Process inherits stdio from parent.
    /// </summary>
    InheritStdio
}

/// <summary>
/// Process signals (subset available on .NET).
/// </summary>
public enum ProcessSignal
{
    Sigterm = 15,
    Sigkill = 9,
    Sigint = 2,
    Sighup = 1
}

/// <summary>
/// Result of a process run.
/// </summary>
public readonly struct ProcessResult
{
    public int ExitCode { get; }
    public string Stdout { get; }
    public string Stderr { get; }
    public int Pid { get; }

    public ProcessResult(int exitCode, string stdout, string stderr, int pid)
    {
        ExitCode = exitCode;
        Stdout = stdout;
        Stderr = stderr;
        Pid = pid;
    }

    public override string ToString() => 
        $"ProcessResult(exitCode: {ExitCode}, stdout: {Stdout.Length} chars, stderr: {Stderr.Length} chars)";
}

/// <summary>
/// Wrapper around a running process.
/// </summary>
public sealed class DartProcess : IDisposable
{
    private readonly Process _process;
    private readonly ProcessStartMode _mode;
    private bool _disposed;

    public DartProcess(Process process, ProcessStartMode mode)
    {
        _process = process;
        _mode = mode;
    }

    /// <summary>
    /// Gets the process ID.
    /// </summary>
    public int Pid => _process.Id;

    /// <summary>
    /// Gets the exit code (only valid after process exits).
    /// </summary>
    public int ExitCode => _process.ExitCode;

    /// <summary>
    /// Gets whether the process has exited.
    /// </summary>
    public bool HasExited => _process.HasExited;

    /// <summary>
    /// Gets the stdin stream.
    /// </summary>
    public StreamWriter? Stdin => _mode != ProcessStartMode.Detached ? _process.StandardInput : null;

    /// <summary>
    /// Gets the stdout stream.
    /// </summary>
    public StreamReader? Stdout => _mode != ProcessStartMode.Detached ? _process.StandardOutput : null;

    /// <summary>
    /// Gets the stderr stream.
    /// </summary>
    public StreamReader? Stderr => _mode != ProcessStartMode.Detached ? _process.StandardError : null;

    /// <summary>
    /// Writes to stdin.
    /// </summary>
    public void Write(string text)
    {
        if (Stdin != null)
        {
            Stdin.Write(text);
            Stdin.Flush();
        }
    }

    /// <summary>
    /// Writes a line to stdin.
    /// </summary>
    public void WriteLine(string? text = null)
    {
        if (Stdin != null)
        {
            Stdin.WriteLine(text);
            Stdin.Flush();
        }
    }

    /// <summary>
    /// Kills the process.
    /// </summary>
    public bool Kill(ProcessSignal signal = ProcessSignal.Sigterm)
    {
        try
        {
            if (signal == ProcessSignal.Sigkill)
            {
                _process.Kill(true);
            }
            else
            {
                _process.Kill();
            }
            return true;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Waits for the process to exit.
    /// </summary>
    public int Wait()
    {
        _process.WaitForExit();
        return _process.ExitCode;
    }

    /// <summary>
    /// Waits for the process to exit asynchronously.
    /// </summary>
    public async Task<int> WaitAsync()
    {
        await _process.WaitForExitAsync();
        return _process.ExitCode;
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            _process.Dispose();
            _disposed = true;
        }
    }
}
