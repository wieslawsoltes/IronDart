// Copyright (c) IronDart Contributors. All rights reserved.
// Licensed under the MIT License.

using IronDart.Kernel;

namespace IronDart.Sdk;

/// <summary>
/// Provides a unified pipeline for compiling Dart source code to IronDart kernel representation.
/// </summary>
public class DartCompilationPipeline
{
    private readonly DartSdkInfo _sdkInfo;
    private readonly DartCompilerFrontEnd _frontEnd;
    private readonly DartLibraryResolver _resolver;
    private readonly SdkConfiguration _configuration;
    private readonly KernelCache _kernelCache;

    public DartCompilationPipeline(SdkConfiguration? configuration = null)
    {
        _configuration = configuration ?? SdkConfiguration.Default;
        _sdkInfo = new DartSdkInfo(_configuration.SdkPath);
        
        var cfeOptions = new CFEOptions
        {
            SoundNullSafety = _configuration.SoundNullSafety,
            Verbose = _configuration.Verbose,
            TimeoutSeconds = _configuration.CompilationTimeout / 1000,
            Defines = _configuration.Defines
        };
        
        _frontEnd = new DartCompilerFrontEnd(_sdkInfo, cfeOptions);
        _resolver = new DartLibraryResolver(_sdkInfo, _configuration);
        _kernelCache = new KernelCache(_configuration);
    }

    /// <summary>
    /// Compiles a Dart source file to a Component.
    /// </summary>
    /// <param name="sourcePath">The path to the Dart source file.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The compilation result containing the Component if successful.</returns>
    public async Task<PipelineResult> CompileFileAsync(string sourcePath, CancellationToken cancellationToken = default)
    {
        var sourceFile = new FileInfo(sourcePath);
        if (!sourceFile.Exists)
        {
            return PipelineResult.Error($"Source file not found: {sourcePath}");
        }

        // Check cache
        if (_configuration.EnableKernelCache)
        {
            var cached = _kernelCache.TryGet(sourcePath, sourceFile.LastWriteTimeUtc);
            if (cached != null)
            {
                return PipelineResult.Success(cached, fromCache: true);
            }
        }

        // Determine output path for the kernel file
        var outputDir = _configuration.GetEffectiveOutputDirectory();
        var outputPath = Path.Combine(outputDir, $"{Path.GetFileNameWithoutExtension(sourcePath)}_{Guid.NewGuid():N}.dill");

        // Compile to kernel binary
        var frontEndResult = await _frontEnd.CompileToKernelAsync(sourcePath, outputPath);
        if (!frontEndResult.Success)
        {
            return PipelineResult.Error(frontEndResult.Errors);
        }

        // Read the kernel binary
        try
        {
            var reader = new KernelReader();
            var component = await Task.Run(() => reader.ReadComponentFromFile(outputPath), cancellationToken);

            // Cache the result
            if (_configuration.EnableKernelCache)
            {
                _kernelCache.Add(sourcePath, sourceFile.LastWriteTimeUtc, component);
            }

            return PipelineResult.Success(component);
        }
        catch (Exception ex)
        {
            return PipelineResult.Error($"Failed to read kernel binary: {ex.Message}");
        }
        finally
        {
            // Clean up the temporary kernel file
            if (File.Exists(outputPath))
            {
                try { File.Delete(outputPath); } catch { }
            }
        }
    }

    /// <summary>
    /// Compiles Dart source code string to a Component.
    /// </summary>
    /// <param name="sourceCode">The Dart source code.</param>
    /// <param name="fileName">Optional file name for error messages.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The compilation result containing the Component if successful.</returns>
    public async Task<PipelineResult> CompileSourceAsync(string sourceCode, string fileName = "main.dart", CancellationToken cancellationToken = default)
    {
        // Create a temp file for the source
        var tempDir = _configuration.GetEffectiveOutputDirectory();
        var sourcePath = Path.Combine(tempDir, Guid.NewGuid().ToString("N"), fileName);
        
        Directory.CreateDirectory(Path.GetDirectoryName(sourcePath)!);
        
        try
        {
            await File.WriteAllTextAsync(sourcePath, sourceCode, cancellationToken);
            return await CompileFileAsync(sourcePath, cancellationToken);
        }
        finally
        {
            // Clean up temp file
            try 
            { 
                File.Delete(sourcePath);
                Directory.Delete(Path.GetDirectoryName(sourcePath)!);
            } 
            catch { }
        }
    }

    /// <summary>
    /// Parses a Dart source file without full compilation.
    /// This is faster but produces a less complete Component.
    /// </summary>
    public async Task<PipelineResult> ParseFileAsync(string sourcePath, CancellationToken cancellationToken = default)
    {
        if (!File.Exists(sourcePath))
        {
            return PipelineResult.Error($"Source file not found: {sourcePath}");
        }

        // Use the analyzer for quick syntax validation
        var analyzeResult = await _frontEnd.AnalyzeAsync(sourcePath);
        if (!analyzeResult.Success && analyzeResult.Diagnostics.Any(d => d.Severity == DiagnosticSeverity.Error))
        {
            return PipelineResult.Error(analyzeResult.Errors);
        }

        // For now, parsing produces the same as compiling
        // In the future, we can add a lighter-weight parsing mode
        return await CompileFileAsync(sourcePath, cancellationToken);
    }

    /// <summary>
    /// Validates Dart source code syntax without compilation.
    /// </summary>
    public async Task<ValidationResult> ValidateSyntaxAsync(string sourcePath)
    {
        var result = await _frontEnd.AnalyzeAsync(sourcePath);
        
        var errors = result.Diagnostics
            .Where(d => d.Severity == DiagnosticSeverity.Error)
            .Select(d => d.ToString())
            .ToList();
            
        var warnings = result.Diagnostics
            .Where(d => d.Severity == DiagnosticSeverity.Warning)
            .Select(d => d.ToString())
            .ToList();
        
        return new ValidationResult
        {
            Success = result.Success || !errors.Any(),
            Errors = errors,
            Warnings = warnings
        };
    }

    /// <summary>
    /// Validates Dart source code string.
    /// </summary>
    public async Task<ValidationResult> ValidateSourceAsync(string sourceCode, string fileName = "main.dart")
    {
        var tempDir = _configuration.GetEffectiveOutputDirectory();
        var sourcePath = Path.Combine(tempDir, Guid.NewGuid().ToString("N"), fileName);
        
        Directory.CreateDirectory(Path.GetDirectoryName(sourcePath)!);
        
        try
        {
            await File.WriteAllTextAsync(sourcePath, sourceCode);
            return await ValidateSyntaxAsync(sourcePath);
        }
        finally
        {
            try 
            { 
                File.Delete(sourcePath);
                Directory.Delete(Path.GetDirectoryName(sourcePath)!);
            } 
            catch { }
        }
    }

    /// <summary>
    /// Gets the library resolver for resolving import URIs.
    /// </summary>
    public DartLibraryResolver LibraryResolver => _resolver;

    /// <summary>
    /// Gets the SDK info.
    /// </summary>
    public DartSdkInfo SdkInfo => _sdkInfo;

    /// <summary>
    /// Gets the configuration.
    /// </summary>
    public SdkConfiguration Configuration => _configuration;

    /// <summary>
    /// Clears all caches.
    /// </summary>
    public void ClearCaches()
    {
        _kernelCache.Clear();
        _resolver.ClearCache();
    }

    /// <summary>
    /// Extracts warnings from error messages (simplified parsing).
    /// </summary>
    private static List<string> ExtractWarnings(List<string> errors)
    {
        return errors.Where(e => e.Contains("warning:", StringComparison.OrdinalIgnoreCase) ||
                                  e.Contains("[INFO]", StringComparison.OrdinalIgnoreCase))
                     .ToList();
    }
}

/// <summary>
/// Result of a pipeline compilation.
/// </summary>
public class PipelineResult
{
    /// <summary>
    /// Whether the compilation succeeded.
    /// </summary>
    public bool IsSuccess { get; private set; }

    /// <summary>
    /// The compiled Component if successful.
    /// </summary>
    public Component? Component { get; private set; }

    /// <summary>
    /// Error messages if compilation failed.
    /// </summary>
    public List<string> Errors { get; private set; } = new();

    /// <summary>
    /// Whether the result was loaded from cache.
    /// </summary>
    public bool FromCache { get; private set; }

    /// <summary>
    /// Compilation time in milliseconds.
    /// </summary>
    public long CompilationTimeMs { get; set; }

    /// <summary>
    /// Creates a successful result.
    /// </summary>
    public static PipelineResult Success(Component component, bool fromCache = false) => new()
    {
        IsSuccess = true,
        Component = component,
        FromCache = fromCache
    };

    /// <summary>
    /// Creates an error result.
    /// </summary>
    public static PipelineResult Error(string error) => new()
    {
        IsSuccess = false,
        Errors = new List<string> { error }
    };

    /// <summary>
    /// Creates an error result from multiple errors.
    /// </summary>
    public static PipelineResult Error(List<string> errors) => new()
    {
        IsSuccess = false,
        Errors = errors
    };
}

/// <summary>
/// Result of syntax validation.
/// </summary>
public class ValidationResult
{
    /// <summary>
    /// Whether the syntax is valid.
    /// </summary>
    public bool Success { get; set; }

    /// <summary>
    /// Syntax errors.
    /// </summary>
    public List<string> Errors { get; set; } = new();

    /// <summary>
    /// Warnings.
    /// </summary>
    public List<string> Warnings { get; set; } = new();
}

/// <summary>
/// Simple in-memory cache for compiled kernels.
/// </summary>
internal class KernelCache
{
    private readonly SdkConfiguration _configuration;
    private readonly Dictionary<string, CacheEntry> _cache = new();
    private readonly object _lock = new();

    public KernelCache(SdkConfiguration configuration)
    {
        _configuration = configuration;
    }

    public Component? TryGet(string sourcePath, DateTime sourceModified)
    {
        lock (_lock)
        {
            if (_cache.TryGetValue(sourcePath, out var entry))
            {
                if (entry.SourceModified >= sourceModified)
                {
                    entry.LastAccessed = DateTime.UtcNow;
                    return entry.Component;
                }
                
                // Entry is stale
                _cache.Remove(sourcePath);
            }
        }
        
        return null;
    }

    public void Add(string sourcePath, DateTime sourceModified, Component component)
    {
        lock (_lock)
        {
            // Evict oldest entries if cache is full
            while (_cache.Count >= _configuration.MaxCacheSize)
            {
                var oldest = _cache.OrderBy(kv => kv.Value.LastAccessed).First();
                _cache.Remove(oldest.Key);
            }

            _cache[sourcePath] = new CacheEntry
            {
                SourcePath = sourcePath,
                SourceModified = sourceModified,
                Component = component,
                LastAccessed = DateTime.UtcNow
            };
        }
    }

    public void Clear()
    {
        lock (_lock)
        {
            _cache.Clear();
        }
    }

    private class CacheEntry
    {
        public string SourcePath { get; set; } = "";
        public DateTime SourceModified { get; set; }
        public Component Component { get; set; } = null!;
        public DateTime LastAccessed { get; set; }
    }
}
