// Copyright (c) IronDart Contributors. All rights reserved.
// Licensed under the MIT License.

namespace IronDart.Sdk;

/// <summary>
/// Configuration options for SDK integration.
/// </summary>
public class SdkConfiguration
{
    /// <summary>
    /// Gets or sets the path to the Dart SDK root directory.
    /// If null, the SDK will be auto-detected.
    /// </summary>
    public string? SdkPath { get; set; }

    /// <summary>
    /// Gets or sets the path to the Flutter SDK root directory.
    /// If null, the Flutter SDK will be auto-detected.
    /// </summary>
    public string? FlutterSdkPath { get; set; }

    /// <summary>
    /// Gets or sets the output directory for compiled kernel files.
    /// Defaults to a temporary directory.
    /// </summary>
    public string? OutputDirectory { get; set; }

    /// <summary>
    /// Gets or sets whether to cache compiled kernel files.
    /// </summary>
    public bool EnableKernelCache { get; set; } = true;

    /// <summary>
    /// Gets or sets the maximum number of cached kernel files.
    /// </summary>
    public int MaxCacheSize { get; set; } = 100;

    /// <summary>
    /// Gets or sets whether to enable sound null safety.
    /// </summary>
    public bool SoundNullSafety { get; set; } = true;

    /// <summary>
    /// Gets or sets whether to use AOT compilation mode.
    /// </summary>
    public bool AotMode { get; set; } = false;

    /// <summary>
    /// Gets or sets the minimum SDK version required.
    /// </summary>
    public Version? MinSdkVersion { get; set; }

    /// <summary>
    /// Gets or sets additional package paths for library resolution.
    /// </summary>
    public List<string> PackagePaths { get; set; } = new();

    /// <summary>
    /// Gets or sets the timeout for compilation operations in milliseconds.
    /// </summary>
    public int CompilationTimeout { get; set; } = 60000;

    /// <summary>
    /// Gets or sets whether to enable verbose output.
    /// </summary>
    public bool Verbose { get; set; } = false;

    /// <summary>
    /// Gets or sets custom defines for the compilation.
    /// </summary>
    public Dictionary<string, string> Defines { get; set; } = new();

    /// <summary>
    /// Gets or sets the target platform for compilation.
    /// </summary>
    public TargetPlatform TargetPlatform { get; set; } = TargetPlatform.Native;

    /// <summary>
    /// Creates a default configuration.
    /// </summary>
    public static SdkConfiguration Default => new();

    /// <summary>
    /// Creates a configuration for Flutter development.
    /// </summary>
    public static SdkConfiguration ForFlutter(string? flutterSdkPath = null) => new()
    {
        FlutterSdkPath = flutterSdkPath,
        TargetPlatform = TargetPlatform.Flutter,
        EnableKernelCache = true
    };

    /// <summary>
    /// Creates a configuration for server-side Dart.
    /// </summary>
    public static SdkConfiguration ForServer() => new()
    {
        TargetPlatform = TargetPlatform.Native,
        AotMode = true,
        EnableKernelCache = true
    };

    /// <summary>
    /// Validates the configuration.
    /// </summary>
    public void Validate()
    {
        if (MaxCacheSize < 0)
            throw new ArgumentException("MaxCacheSize cannot be negative", nameof(MaxCacheSize));

        if (CompilationTimeout <= 0)
            throw new ArgumentException("CompilationTimeout must be positive", nameof(CompilationTimeout));
    }

    /// <summary>
    /// Gets the effective output directory, creating a temp directory if needed.
    /// </summary>
    public string GetEffectiveOutputDirectory()
    {
        if (!string.IsNullOrEmpty(OutputDirectory))
        {
            Directory.CreateDirectory(OutputDirectory);
            return OutputDirectory;
        }

        var tempPath = Path.Combine(Path.GetTempPath(), "IronDart", "kernel");
        Directory.CreateDirectory(tempPath);
        return tempPath;
    }
}

/// <summary>
/// Target platform for compilation.
/// </summary>
public enum TargetPlatform
{
    /// <summary>
    /// Native platform (current OS).
    /// </summary>
    Native,

    /// <summary>
    /// Flutter/Dart VM.
    /// </summary>
    Flutter,

    /// <summary>
    /// Web (JavaScript).
    /// </summary>
    Web,

    /// <summary>
    /// Windows native.
    /// </summary>
    Windows,

    /// <summary>
    /// macOS native.
    /// </summary>
    MacOS,

    /// <summary>
    /// Linux native.
    /// </summary>
    Linux,

    /// <summary>
    /// iOS.
    /// </summary>
    iOS,

    /// <summary>
    /// Android.
    /// </summary>
    Android
}
