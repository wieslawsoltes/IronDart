// Copyright (c) IronDart Contributors. All rights reserved.
// Licensed under the MIT License.

using System.Diagnostics;
using System.Text;
using System.Text.Json;

namespace IronDart.Sdk;

/// <summary>
/// Represents the configuration and location of a Dart SDK installation.
/// </summary>
public class DartSdkInfo
{
    private readonly string? _configuredPath;

    /// <summary>
    /// Path to the Dart SDK root directory.
    /// </summary>
    public string? SdkPath { get; private set; }

    /// <summary>
    /// Path to the dart executable.
    /// </summary>
    public string? DartExecutable { get; private set; }

    /// <summary>
    /// Path to the Dart SDK's lib directory containing dart:* libraries.
    /// </summary>
    public string? LibraryPath { get; private set; }

    /// <summary>
    /// Path to the Dart SDK's pkg directory containing internal packages.
    /// </summary>
    public string? PackagePath { get; private set; }

    /// <summary>
    /// Dart SDK version.
    /// </summary>
    public DartVersion? Version { get; private set; }

    /// <summary>
    /// Whether this SDK is from the IronDart submodule.
    /// </summary>
    public bool IsSubmodule { get; private set; }

    /// <summary>
    /// Creates a DartSdkInfo that will auto-discover the SDK.
    /// </summary>
    public DartSdkInfo(string? configuredPath = null)
    {
        _configuredPath = configuredPath;
        if (!string.IsNullOrEmpty(configuredPath))
        {
            InitializeFromPath(configuredPath);
        }
    }

    private DartSdkInfo(string sdkPath, DartVersion version, bool isSubmodule)
    {
        InitializeFromPath(sdkPath, version, isSubmodule);
    }

    private void InitializeFromPath(string sdkPath, DartVersion? version = null, bool isSubmodule = false)
    {
        SdkPath = sdkPath;
        Version = version ?? GetSdkVersion(sdkPath);
        IsSubmodule = isSubmodule;
        
        DartExecutable = OperatingSystem.IsWindows()
            ? Path.Combine(sdkPath, "bin", "dart.exe")
            : Path.Combine(sdkPath, "bin", "dart");
            
        LibraryPath = Path.Combine(sdkPath, "lib");
        PackagePath = Path.Combine(sdkPath, "pkg");
    }

    /// <summary>
    /// Gets the SDK path asynchronously, discovering if needed.
    /// </summary>
    public Task<string?> GetSdkPathAsync()
    {
        if (!string.IsNullOrEmpty(SdkPath))
            return Task.FromResult<string?>(SdkPath);

        // Auto-discover
        var discovered = Discover();
        if (discovered != null)
        {
            SdkPath = discovered.SdkPath;
            DartExecutable = discovered.DartExecutable;
            LibraryPath = discovered.LibraryPath;
            PackagePath = discovered.PackagePath;
            Version = discovered.Version;
            IsSubmodule = discovered.IsSubmodule;
        }

        return Task.FromResult(SdkPath);
    }

    /// <summary>
    /// Discovers the Dart SDK from various locations.
    /// </summary>
    public static DartSdkInfo? Discover(string? workspaceRoot = null)
    {
        // Priority 1: IronDart submodule
        if (workspaceRoot != null)
        {
            var submodulePath = Path.Combine(workspaceRoot, "external", "dart-sdk");
            if (IsValidSdk(submodulePath))
            {
                var version = GetSdkVersion(submodulePath);
                if (version != null)
                {
                    var info = new DartSdkInfo();
                    info.InitializeFromPath(submodulePath, version, true);
                    return info;
                }
            }
        }

        // Priority 2: DART_SDK environment variable
        var envSdk = Environment.GetEnvironmentVariable("DART_SDK");
        if (!string.IsNullOrEmpty(envSdk) && IsValidSdk(envSdk))
        {
            var version = GetSdkVersion(envSdk);
            if (version != null)
            {
                var info = new DartSdkInfo();
                info.InitializeFromPath(envSdk, version, false);
                return info;
            }
        }

        // Priority 3: Find dart in PATH and derive SDK path
        var dartInPath = FindDartInPath();
        if (dartInPath != null)
        {
            // dart executable is in SDK/bin/dart, so SDK is two directories up
            var binDir = Path.GetDirectoryName(dartInPath);
            var sdkPath = binDir != null ? Path.GetDirectoryName(binDir) : null;
            
            if (sdkPath != null && IsValidSdk(sdkPath))
            {
                var version = GetSdkVersion(sdkPath);
                if (version != null)
                {
                    var info = new DartSdkInfo();
                    info.InitializeFromPath(sdkPath, version, false);
                    return info;
                }
            }
        }

        // Priority 4: Common installation paths
        var commonPaths = GetCommonSdkPaths();
        foreach (var path in commonPaths)
        {
            if (IsValidSdk(path))
            {
                var version = GetSdkVersion(path);
                if (version != null)
                {
                    var info = new DartSdkInfo();
                    info.InitializeFromPath(path, version, false);
                    return info;
                }
            }
        }

        return null;
    }

    /// <summary>
    /// Creates a DartSdkInfo from an explicit path.
    /// </summary>
    public static DartSdkInfo? FromPath(string sdkPath)
    {
        if (!IsValidSdk(sdkPath))
            return null;
            
        var version = GetSdkVersion(sdkPath);
        if (version == null)
            return null;

        var info = new DartSdkInfo();
        info.InitializeFromPath(sdkPath, version, false);
        return info;
    }

    /// <summary>
    /// Gets the path to a dart:* library source.
    /// </summary>
    public string? GetLibraryPath(string libraryName)
    {
        // libraryName should be like "core", "async", "io", etc.
        if (LibraryPath == null) return null;
        var libPath = Path.Combine(LibraryPath, libraryName);
        return Directory.Exists(libPath) ? libPath : null;
    }

    /// <summary>
    /// Gets the path to the main library file for a dart:* library.
    /// </summary>
    public string? GetLibraryMainFile(string libraryName)
    {
        var libPath = GetLibraryPath(libraryName);
        if (libPath == null) return null;
        
        var mainFile = Path.Combine(libPath, $"{libraryName}.dart");
        return File.Exists(mainFile) ? mainFile : null;
    }

    /// <summary>
    /// Gets the libraries.json file which describes SDK libraries.
    /// </summary>
    public string? GetLibrariesJson()
    {
        if (LibraryPath == null) return null;
        var path = Path.Combine(LibraryPath, "libraries.json");
        return File.Exists(path) ? path : null;
    }

    /// <summary>
    /// Lists all available dart:* libraries in this SDK.
    /// </summary>
    public IEnumerable<string> GetAvailableLibraries()
    {
        if (LibraryPath == null || !Directory.Exists(LibraryPath))
            yield break;

        foreach (var dir in Directory.GetDirectories(LibraryPath))
        {
            var name = Path.GetFileName(dir);
            // Skip internal directories
            if (name.StartsWith("_") || name == "html" || name == "svg")
                continue;
            
            var mainFile = Path.Combine(dir, $"{name}.dart");
            if (File.Exists(mainFile))
                yield return name;
        }
    }

    private static bool IsValidSdk(string path)
    {
        if (!Directory.Exists(path))
            return false;

        // Check for essential SDK components
        var libDir = Path.Combine(path, "lib");
        var binDir = Path.Combine(path, "bin");
        
        if (!Directory.Exists(libDir) || !Directory.Exists(binDir))
            return false;

        // Check for dart executable
        var dartExe = OperatingSystem.IsWindows()
            ? Path.Combine(binDir, "dart.exe")
            : Path.Combine(binDir, "dart");
            
        if (!File.Exists(dartExe))
            return false;

        // Check for core library
        var coreLib = Path.Combine(libDir, "core", "core.dart");
        return File.Exists(coreLib);
    }

    private static DartVersion? GetSdkVersion(string sdkPath)
    {
        var versionFile = Path.Combine(sdkPath, "version");
        if (!File.Exists(versionFile))
            return null;

        try
        {
            var versionText = File.ReadAllText(versionFile).Trim();
            return DartVersion.Parse(versionText);
        }
        catch
        {
            return null;
        }
    }

    private static string? FindDartInPath()
    {
        var pathEnv = Environment.GetEnvironmentVariable("PATH");
        if (pathEnv == null)
            return null;

        var separator = OperatingSystem.IsWindows() ? ';' : ':';
        var dartName = OperatingSystem.IsWindows() ? "dart.exe" : "dart";

        foreach (var path in pathEnv.Split(separator))
        {
            var dartPath = Path.Combine(path, dartName);
            if (File.Exists(dartPath))
                return dartPath;
        }

        return null;
    }

    private static string[] GetCommonSdkPaths()
    {
        if (OperatingSystem.IsWindows())
        {
            return new[]
            {
                @"C:\tools\dart-sdk",
                @"C:\Program Files\Dart\dart-sdk",
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "dart-sdk"),
            };
        }
        else if (OperatingSystem.IsMacOS())
        {
            return new[]
            {
                "/usr/local/opt/dart/libexec",
                "/opt/homebrew/opt/dart/libexec",
                "/usr/local/dart-sdk",
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "dart-sdk"),
            };
        }
        else // Linux
        {
            return new[]
            {
                "/usr/lib/dart",
                "/opt/dart-sdk",
                "/usr/local/dart-sdk",
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "dart-sdk"),
            };
        }
    }

    public override string ToString() => $"Dart SDK {Version} at {SdkPath}";
}

/// <summary>
/// Represents a Dart SDK version.
/// </summary>
public class DartVersion : IComparable<DartVersion>
{
    public int Major { get; }
    public int Minor { get; }
    public int Patch { get; }
    public string? Prerelease { get; }
    public string? Build { get; }
    public string Raw { get; }

    private DartVersion(int major, int minor, int patch, string? prerelease, string? build, string raw)
    {
        Major = major;
        Minor = minor;
        Patch = patch;
        Prerelease = prerelease;
        Build = build;
        Raw = raw;
    }

    public static DartVersion? Parse(string versionString)
    {
        if (string.IsNullOrWhiteSpace(versionString))
            return null;

        var raw = versionString;
        string? prerelease = null;
        string? build = null;

        // Handle build metadata (+...)
        var buildIndex = versionString.IndexOf('+');
        if (buildIndex >= 0)
        {
            build = versionString[(buildIndex + 1)..];
            versionString = versionString[..buildIndex];
        }

        // Handle prerelease (-...)
        var prereleaseIndex = versionString.IndexOf('-');
        if (prereleaseIndex >= 0)
        {
            prerelease = versionString[(prereleaseIndex + 1)..];
            versionString = versionString[..prereleaseIndex];
        }

        // Parse major.minor.patch
        var parts = versionString.Split('.');
        if (parts.Length < 2)
            return null;

        if (!int.TryParse(parts[0], out var major))
            return null;
        if (!int.TryParse(parts[1], out var minor))
            return null;
        
        var patch = 0;
        if (parts.Length >= 3 && !int.TryParse(parts[2], out patch))
            patch = 0;

        return new DartVersion(major, minor, patch, prerelease, build, raw);
    }

    public int CompareTo(DartVersion? other)
    {
        if (other == null) return 1;
        
        var result = Major.CompareTo(other.Major);
        if (result != 0) return result;
        
        result = Minor.CompareTo(other.Minor);
        if (result != 0) return result;
        
        result = Patch.CompareTo(other.Patch);
        if (result != 0) return result;

        // Prerelease versions are lower than release
        if (Prerelease == null && other.Prerelease != null) return 1;
        if (Prerelease != null && other.Prerelease == null) return -1;
        
        return string.Compare(Prerelease, other.Prerelease, StringComparison.Ordinal);
    }

    public bool IsAtLeast(int major, int minor = 0, int patch = 0)
    {
        if (Major > major) return true;
        if (Major < major) return false;
        if (Minor > minor) return true;
        if (Minor < minor) return false;
        return Patch >= patch;
    }

    public override string ToString() => Raw;
    
    public string ToShortString() => $"{Major}.{Minor}.{Patch}";
}
