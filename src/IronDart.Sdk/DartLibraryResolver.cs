// Copyright (c) IronDart Contributors. All rights reserved.
// Licensed under the MIT License.

namespace IronDart.Sdk;

/// <summary>
/// Discovers and resolves Dart SDK libraries.
/// </summary>
public class DartLibraryResolver
{
    private readonly DartSdkInfo _sdkInfo;
    private readonly SdkConfiguration _configuration;
    private readonly Dictionary<string, string> _libraryCache = new();
    private readonly Dictionary<string, LibraryInfo> _libraryInfoCache = new();

    public DartLibraryResolver(DartSdkInfo sdkInfo, SdkConfiguration? configuration = null)
    {
        _sdkInfo = sdkInfo ?? throw new ArgumentNullException(nameof(sdkInfo));
        _configuration = configuration ?? SdkConfiguration.Default;
    }

    /// <summary>
    /// Resolves a library URI to a file path.
    /// </summary>
    /// <param name="uri">The library URI (e.g., "dart:core", "package:flutter/material.dart")</param>
    /// <returns>The resolved file path, or null if not found.</returns>
    public async Task<string?> ResolveLibraryAsync(string uri)
    {
        if (_libraryCache.TryGetValue(uri, out var cached))
            return cached;

        string? resolved = null;

        if (uri.StartsWith("dart:"))
        {
            resolved = await ResolveDartLibraryAsync(uri);
        }
        else if (uri.StartsWith("package:"))
        {
            resolved = await ResolvePackageLibraryAsync(uri);
        }
        else if (uri.StartsWith("file:"))
        {
            resolved = new Uri(uri).LocalPath;
        }
        else if (Path.IsPathRooted(uri))
        {
            resolved = uri;
        }

        if (resolved != null)
            _libraryCache[uri] = resolved;

        return resolved;
    }

    /// <summary>
    /// Resolves a dart: URI to a file path.
    /// </summary>
    private async Task<string?> ResolveDartLibraryAsync(string uri)
    {
        if (!uri.StartsWith("dart:"))
            return null;

        var libraryName = uri.Substring(5); // Remove "dart:"
        
        // Handle internal libraries (dart:_internal, dart:_http, etc.)
        if (libraryName.StartsWith("_"))
        {
            libraryName = libraryName.Substring(1);
        }

        var sdkPath = await _sdkInfo.GetSdkPathAsync();
        if (sdkPath == null)
            return null;

        // Map common library names to their locations
        var libraryPath = GetDartLibraryPath(sdkPath, libraryName);
        
        return File.Exists(libraryPath) ? libraryPath : null;
    }

    /// <summary>
    /// Gets the path for a standard Dart library.
    /// </summary>
    private static string GetDartLibraryPath(string sdkPath, string libraryName)
    {
        // Standard library mapping
        var mapping = new Dictionary<string, string>
        {
            ["async"] = "async/async.dart",
            ["collection"] = "collection/collection.dart",
            ["convert"] = "convert/convert.dart",
            ["core"] = "core/core.dart",
            ["developer"] = "developer/developer.dart",
            ["ffi"] = "ffi/ffi.dart",
            ["io"] = "io/io.dart",
            ["isolate"] = "isolate/isolate.dart",
            ["math"] = "math/math.dart",
            ["mirrors"] = "mirrors/mirrors.dart",
            ["typed_data"] = "typed_data/typed_data.dart",
            ["html"] = "html/html_dart2js.dart",
            ["indexed_db"] = "indexed_db/indexed_db_dart2js.dart",
            ["js"] = "js/js.dart",
            ["js_util"] = "js_util/js_util.dart",
            ["svg"] = "svg/svg_dart2js.dart",
            ["web_audio"] = "web_audio/web_audio_dart2js.dart",
            ["web_gl"] = "web_gl/web_gl_dart2js.dart",
            ["web_sql"] = "web_sql/web_sql_dart2js.dart",
        };

        if (mapping.TryGetValue(libraryName, out var relativePath))
        {
            return Path.Combine(sdkPath, "lib", relativePath);
        }

        // Default: assume library_name/library_name.dart structure
        return Path.Combine(sdkPath, "lib", libraryName, $"{libraryName}.dart");
    }

    /// <summary>
    /// Resolves a package: URI to a file path.
    /// </summary>
    private async Task<string?> ResolvePackageLibraryAsync(string uri)
    {
        if (!uri.StartsWith("package:"))
            return null;

        var packagePath = uri.Substring(8); // Remove "package:"
        var separatorIndex = packagePath.IndexOf('/');
        
        if (separatorIndex < 0)
            return null;

        var packageName = packagePath.Substring(0, separatorIndex);
        var filePath = packagePath.Substring(separatorIndex + 1);

        // Search in configured package paths
        foreach (var basePath in _configuration.PackagePaths)
        {
            var fullPath = Path.Combine(basePath, packageName, "lib", filePath);
            if (File.Exists(fullPath))
                return fullPath;
        }

        // Search in .dart_tool/package_config.json
        var packageConfigPath = await FindPackageConfigAsync();
        if (packageConfigPath != null)
        {
            var resolved = await ResolveFromPackageConfigAsync(packageConfigPath, packageName, filePath);
            if (resolved != null)
                return resolved;
        }

        // Search in pub cache
        var pubCachePath = GetPubCachePath();
        if (pubCachePath != null)
        {
            var cacheResolved = await ResolveFromPubCacheAsync(pubCachePath, packageName, filePath);
            if (cacheResolved != null)
                return cacheResolved;
        }

        return null;
    }

    /// <summary>
    /// Finds the nearest .dart_tool/package_config.json file.
    /// </summary>
    private Task<string?> FindPackageConfigAsync()
    {
        var currentDir = Directory.GetCurrentDirectory();
        
        while (!string.IsNullOrEmpty(currentDir))
        {
            var packageConfig = Path.Combine(currentDir, ".dart_tool", "package_config.json");
            if (File.Exists(packageConfig))
                return Task.FromResult<string?>(packageConfig);

            currentDir = Path.GetDirectoryName(currentDir);
        }

        return Task.FromResult<string?>(null);
    }

    /// <summary>
    /// Resolves a package from package_config.json.
    /// </summary>
    private async Task<string?> ResolveFromPackageConfigAsync(string configPath, string packageName, string filePath)
    {
        try
        {
            var json = await File.ReadAllTextAsync(configPath);
            var config = System.Text.Json.JsonSerializer.Deserialize<PackageConfig>(json);
            
            if (config?.Packages == null)
                return null;

            var package = config.Packages.FirstOrDefault(p => p.Name == packageName);
            if (package?.RootUri == null)
                return null;

            var rootUri = package.RootUri;
            var packageUri = package.PackageUri ?? "lib/";
            
            // Handle relative paths
            if (!rootUri.StartsWith("file:"))
            {
                var configDir = Path.GetDirectoryName(configPath)!;
                rootUri = Path.Combine(configDir, rootUri);
            }
            else
            {
                rootUri = new Uri(rootUri).LocalPath;
            }

            var fullPath = Path.Combine(rootUri, packageUri.TrimEnd('/'), filePath);
            return File.Exists(fullPath) ? fullPath : null;
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Resolves a package from the pub cache.
    /// </summary>
    private Task<string?> ResolveFromPubCacheAsync(string pubCachePath, string packageName, string filePath)
    {
        var hostedPath = Path.Combine(pubCachePath, "hosted", "pub.dev");
        
        if (!Directory.Exists(hostedPath))
            return Task.FromResult<string?>(null);

        // Find the latest version of the package
        var packageDirs = Directory.GetDirectories(hostedPath, $"{packageName}-*")
            .OrderByDescending(d => d)
            .ToList();

        foreach (var packageDir in packageDirs)
        {
            var fullPath = Path.Combine(packageDir, "lib", filePath);
            if (File.Exists(fullPath))
                return Task.FromResult<string?>(fullPath);
        }

        return Task.FromResult<string?>(null);
    }

    /// <summary>
    /// Gets the pub cache path.
    /// </summary>
    private static string? GetPubCachePath()
    {
        // Check PUB_CACHE environment variable
        var pubCache = Environment.GetEnvironmentVariable("PUB_CACHE");
        if (!string.IsNullOrEmpty(pubCache) && Directory.Exists(pubCache))
            return pubCache;

        // Default locations
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        
        var defaultPath = Path.Combine(home, ".pub-cache");
        if (Directory.Exists(defaultPath))
            return defaultPath;

        // Windows alternative
        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var windowsPath = Path.Combine(localAppData, "Pub", "Cache");
        if (Directory.Exists(windowsPath))
            return windowsPath;

        return null;
    }

    /// <summary>
    /// Gets information about a library.
    /// </summary>
    public async Task<LibraryInfo?> GetLibraryInfoAsync(string uri)
    {
        if (_libraryInfoCache.TryGetValue(uri, out var cached))
            return cached;

        var path = await ResolveLibraryAsync(uri);
        if (path == null)
            return null;

        var info = new LibraryInfo
        {
            Uri = uri,
            Path = path,
            Exists = File.Exists(path)
        };

        if (info.Exists)
        {
            var fileInfo = new FileInfo(path);
            info.Size = fileInfo.Length;
            info.LastModified = fileInfo.LastWriteTimeUtc;
            
            // Parse library directive to get actual library name
            info.LibraryName = await ParseLibraryNameAsync(path);
        }

        _libraryInfoCache[uri] = info;
        return info;
    }

    /// <summary>
    /// Parses the library name from a Dart file.
    /// </summary>
    private static async Task<string?> ParseLibraryNameAsync(string path)
    {
        try
        {
            using var reader = new StreamReader(path);
            string? line;
            while ((line = await reader.ReadLineAsync()) != null)
            {
                line = line.Trim();
                
                // Skip comments
                if (line.StartsWith("//") || line.StartsWith("/*"))
                    continue;

                // Look for library directive
                if (line.StartsWith("library "))
                {
                    var endIndex = line.IndexOf(';');
                    if (endIndex > 8)
                    {
                        return line.Substring(8, endIndex - 8).Trim();
                    }
                }

                // Stop searching after first non-comment, non-empty line that's not a directive
                if (!string.IsNullOrEmpty(line) && !line.StartsWith("import") && 
                    !line.StartsWith("export") && !line.StartsWith("part") &&
                    !line.StartsWith("library"))
                {
                    break;
                }
            }
        }
        catch
        {
            // Ignore parsing errors
        }

        return null;
    }

    /// <summary>
    /// Gets all core Dart libraries.
    /// </summary>
    public async Task<IReadOnlyList<string>> GetCoreLibrariesAsync()
    {
        var sdkPath = await _sdkInfo.GetSdkPathAsync();
        if (sdkPath == null)
            return Array.Empty<string>();

        var libPath = Path.Combine(sdkPath, "lib");
        if (!Directory.Exists(libPath))
            return Array.Empty<string>();

        var libraries = new List<string>();
        
        foreach (var dir in Directory.GetDirectories(libPath))
        {
            var dirName = Path.GetFileName(dir);
            
            // Skip internal directories
            if (dirName.StartsWith("_"))
                continue;

            var mainFile = Path.Combine(dir, $"{dirName}.dart");
            if (File.Exists(mainFile))
            {
                libraries.Add($"dart:{dirName}");
            }
        }

        return libraries.OrderBy(l => l).ToList();
    }

    /// <summary>
    /// Clears the library cache.
    /// </summary>
    public void ClearCache()
    {
        _libraryCache.Clear();
        _libraryInfoCache.Clear();
    }
}

/// <summary>
/// Information about a Dart library.
/// </summary>
public class LibraryInfo
{
    /// <summary>
    /// The library URI (e.g., "dart:core").
    /// </summary>
    public string Uri { get; set; } = "";

    /// <summary>
    /// The resolved file path.
    /// </summary>
    public string Path { get; set; } = "";

    /// <summary>
    /// Whether the library file exists.
    /// </summary>
    public bool Exists { get; set; }

    /// <summary>
    /// The size of the library file in bytes.
    /// </summary>
    public long Size { get; set; }

    /// <summary>
    /// The last modified time of the library file.
    /// </summary>
    public DateTime LastModified { get; set; }

    /// <summary>
    /// The library name from the library directive.
    /// </summary>
    public string? LibraryName { get; set; }
}

/// <summary>
/// Model for package_config.json.
/// </summary>
internal class PackageConfig
{
    public int ConfigVersion { get; set; }
    public List<PackageConfigEntry>? Packages { get; set; }
}

/// <summary>
/// Model for a package entry in package_config.json.
/// </summary>
internal class PackageConfigEntry
{
    public string? Name { get; set; }
    public string? RootUri { get; set; }
    public string? PackageUri { get; set; }
    public string? LanguageVersion { get; set; }
}
