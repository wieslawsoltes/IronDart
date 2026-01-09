// Copyright (c) IronDart Contributors. All rights reserved.
// Licensed under the MIT License.

using IronDart.Sdk;
using Xunit;

namespace IronDart.Tests.Sdk;

/// <summary>
/// Tests for SdkConfiguration.
/// </summary>
public class SdkConfigurationTests
{
    [Fact]
    public void Default_ShouldReturnValidConfiguration()
    {
        // Act
        var config = SdkConfiguration.Default;

        // Assert
        Assert.NotNull(config);
        Assert.True(config.EnableKernelCache);
        Assert.True(config.SoundNullSafety);
        Assert.False(config.AotMode);
        Assert.False(config.Verbose);
    }

    [Fact]
    public void ForFlutter_ShouldSetFlutterTargetPlatform()
    {
        // Act
        var config = SdkConfiguration.ForFlutter();

        // Assert
        Assert.Equal(TargetPlatform.Flutter, config.TargetPlatform);
        Assert.True(config.EnableKernelCache);
    }

    [Fact]
    public void ForServer_ShouldEnableAotMode()
    {
        // Act
        var config = SdkConfiguration.ForServer();

        // Assert
        Assert.True(config.AotMode);
        Assert.Equal(TargetPlatform.Native, config.TargetPlatform);
    }

    [Fact]
    public void Validate_ShouldNotThrow_ForValidConfiguration()
    {
        // Arrange
        var config = new SdkConfiguration
        {
            MaxCacheSize = 100,
            CompilationTimeout = 60000
        };

        // Act & Assert - should not throw
        config.Validate();
    }

    [Fact]
    public void Validate_ShouldThrow_ForNegativeCacheSize()
    {
        // Arrange
        var config = new SdkConfiguration
        {
            MaxCacheSize = -1
        };

        // Act & Assert
        Assert.Throws<ArgumentException>(() => config.Validate());
    }

    [Fact]
    public void Validate_ShouldThrow_ForZeroTimeout()
    {
        // Arrange
        var config = new SdkConfiguration
        {
            CompilationTimeout = 0
        };

        // Act & Assert
        Assert.Throws<ArgumentException>(() => config.Validate());
    }

    [Fact]
    public void GetEffectiveOutputDirectory_ShouldCreateDirectory()
    {
        // Arrange
        var config = new SdkConfiguration
        {
            OutputDirectory = null // Use temp
        };

        // Act
        var outputDir = config.GetEffectiveOutputDirectory();

        // Assert
        Assert.NotNull(outputDir);
        Assert.True(Directory.Exists(outputDir));
    }

    [Fact]
    public void GetEffectiveOutputDirectory_ShouldUseConfiguredPath()
    {
        // Arrange
        var tempPath = Path.Combine(Path.GetTempPath(), "IronDart_Test_" + Guid.NewGuid().ToString("N"));
        var config = new SdkConfiguration
        {
            OutputDirectory = tempPath
        };

        try
        {
            // Act
            var outputDir = config.GetEffectiveOutputDirectory();

            // Assert
            Assert.Equal(tempPath, outputDir);
            Assert.True(Directory.Exists(outputDir));
        }
        finally
        {
            // Cleanup
            if (Directory.Exists(tempPath))
                Directory.Delete(tempPath, true);
        }
    }

    [Fact]
    public void Defines_ShouldBeModifiable()
    {
        // Arrange
        var config = new SdkConfiguration();

        // Act
        config.Defines["FLUTTER_WEB"] = "true";
        config.Defines["DEBUG"] = "1";

        // Assert
        Assert.Equal(2, config.Defines.Count);
        Assert.Equal("true", config.Defines["FLUTTER_WEB"]);
    }

    [Fact]
    public void PackagePaths_ShouldBeModifiable()
    {
        // Arrange
        var config = new SdkConfiguration();

        // Act
        config.PackagePaths.Add("/path/to/packages");

        // Assert
        Assert.Single(config.PackagePaths);
    }
}

/// <summary>
/// Tests for DartLibraryResolver.
/// </summary>
public class DartLibraryResolverTests
{
    [SkippableFact]
    public async Task ResolveLibraryAsync_ShouldResolveDartCore()
    {
        // Arrange
        var sdk = DartSdkInfo.Discover();
        Skip.If(sdk == null, "Dart SDK not installed");
        
        var resolver = new DartLibraryResolver(sdk);

        // Act
        var path = await resolver.ResolveLibraryAsync("dart:core");

        // Assert
        Assert.NotNull(path);
        Assert.True(File.Exists(path));
    }

    [SkippableFact]
    public async Task ResolveLibraryAsync_ShouldResolveDartAsync()
    {
        // Arrange
        var sdk = DartSdkInfo.Discover();
        Skip.If(sdk == null, "Dart SDK not installed");
        
        var resolver = new DartLibraryResolver(sdk);

        // Act
        var path = await resolver.ResolveLibraryAsync("dart:async");

        // Assert
        Assert.NotNull(path);
        Assert.True(File.Exists(path));
    }

    [SkippableFact]
    public async Task GetLibraryInfoAsync_ShouldReturnInfo()
    {
        // Arrange
        var sdk = DartSdkInfo.Discover();
        Skip.If(sdk == null, "Dart SDK not installed");
        
        var resolver = new DartLibraryResolver(sdk);

        // Act
        var info = await resolver.GetLibraryInfoAsync("dart:core");

        // Assert
        Assert.NotNull(info);
        Assert.True(info!.Exists);
        Assert.True(info.Size > 0);
    }

    [SkippableFact]
    public async Task GetCoreLibrariesAsync_ShouldReturnList()
    {
        // Arrange
        var sdk = DartSdkInfo.Discover();
        Skip.If(sdk == null, "Dart SDK not installed");
        
        var resolver = new DartLibraryResolver(sdk);

        // Act
        var libraries = await resolver.GetCoreLibrariesAsync();

        // Assert
        Assert.NotNull(libraries);
        Assert.NotEmpty(libraries);
        Assert.Contains(libraries, l => l == "dart:core");
    }

    [Fact]
    public void ClearCache_ShouldNotThrow()
    {
        // Arrange
        var sdk = new DartSdkInfo();
        var resolver = new DartLibraryResolver(sdk);

        // Act & Assert - should not throw
        resolver.ClearCache();
    }

    [Fact]
    public async Task ResolveLibraryAsync_ShouldReturnNull_ForUnknownLibrary()
    {
        // Arrange
        var sdk = new DartSdkInfo();
        var resolver = new DartLibraryResolver(sdk);

        // Act
        var path = await resolver.ResolveLibraryAsync("dart:nonexistent_library");

        // Assert
        Assert.Null(path);
    }

    [Fact]
    public async Task ResolveLibraryAsync_ShouldHandleAbsolutePaths()
    {
        // Arrange
        var sdk = new DartSdkInfo();
        var resolver = new DartLibraryResolver(sdk);
        var absolutePath = "/some/absolute/path.dart";

        // Act
        var result = await resolver.ResolveLibraryAsync(absolutePath);

        // Assert
        // Should return the path itself (even if it doesn't exist)
        Assert.Equal(absolutePath, result);
    }
}
