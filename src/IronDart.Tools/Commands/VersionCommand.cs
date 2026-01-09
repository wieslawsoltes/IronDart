// Copyright (c) IronDart Contributors. All rights reserved.
// Licensed under the MIT License.

using System.Runtime.InteropServices;

namespace IronDart.Tools.Commands;

/// <summary>
/// Command to display version information.
/// </summary>
public class VersionCommand : CommandBase
{
    public override string Name => "version";
    public override string Description => "Display IronDart version information.";
    public override string Usage => "version";

    public override int Execute(string[] args)
    {
        var version = typeof(VersionCommand).Assembly.GetName().Version ?? new Version(1, 0, 0);
        
        Console.WriteLine($"IronDart {version.Major}.{version.Minor}.{version.Build}");
        Console.WriteLine();
        Console.WriteLine("Dart language implementation for the .NET CLR");
        Console.WriteLine();
        Console.WriteLine("Runtime Information:");
        Console.WriteLine($"  .NET Runtime:     {Environment.Version}");
        Console.WriteLine($"  OS:               {Environment.OSVersion}");
        Console.WriteLine($"  Architecture:     {RuntimeInformation.ProcessArchitecture}");
        Console.WriteLine();
        
        // Try to find Dart SDK
        var dartSdk = FindDartSdk();
        if (dartSdk != null)
        {
            Console.WriteLine($"  Dart SDK:         {dartSdk}");
            var dartVersion = GetDartVersion(dartSdk);
            if (dartVersion != null)
            {
                Console.WriteLine($"  Dart Version:     {dartVersion}");
            }
        }
        else
        {
            Console.WriteLine("  Dart SDK:         Not found");
        }

        return 0;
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
                    return Directory.GetParent(path)?.FullName;
                }
            }
        }

        return null;
    }

    private static string? GetDartVersion(string sdkPath)
    {
        var versionFile = Path.Combine(sdkPath, "version");
        if (File.Exists(versionFile))
        {
            return File.ReadAllText(versionFile).Trim();
        }

        // Try running dart --version
        try
        {
            var dartExe = Path.Combine(sdkPath, "bin", "dart");
            var process = new System.Diagnostics.Process
            {
                StartInfo = new System.Diagnostics.ProcessStartInfo
                {
                    FileName = dartExe,
                    Arguments = "--version",
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                }
            };
            process.Start();
            var output = process.StandardError.ReadToEnd();
            process.WaitForExit();
            return output.Trim();
        }
        catch
        {
            return null;
        }
    }
}
