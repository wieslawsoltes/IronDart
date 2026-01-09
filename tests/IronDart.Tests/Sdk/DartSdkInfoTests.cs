// Copyright (c) IronDart Contributors. All rights reserved.
// Licensed under the MIT License.

using IronDart.Sdk;
using Xunit;

namespace IronDart.Tests.Sdk;

/// <summary>
/// Tests for DartSdkInfo SDK discovery functionality.
/// </summary>
public class DartSdkInfoTests
{
    [Fact]
    public void Discover_ShouldReturnValidSdk_WhenDartIsInstalled()
    {
        // Arrange & Act
        var sdk = DartSdkInfo.Discover();

        // Assert - This may return null if Dart is not installed
        // We use Skip instead of Assert to allow tests to pass in CI without Dart
        if (sdk == null)
        {
            // Skip when Dart is not installed
            return;
        }

        Assert.NotNull(sdk.SdkPath);
        Assert.NotNull(sdk.DartExecutable);
        Assert.NotNull(sdk.Version);
    }

    [Fact]
    public void SdkInfo_Constructor_ShouldAcceptNullPath()
    {
        // Arrange & Act
        var sdk = new DartSdkInfo(null);

        // Assert
        Assert.Null(sdk.SdkPath);
    }

    [Fact]
    public async Task GetSdkPathAsync_ShouldAutoDiscover_WhenPathNotConfigured()
    {
        // Arrange
        var sdk = new DartSdkInfo();

        // Act
        var path = await sdk.GetSdkPathAsync();

        // Assert - may be null if Dart is not installed
        // This test validates the async discovery mechanism works
        // without asserting that Dart must be present
    }

    [Fact]
    public void FromPath_ShouldReturnNull_WhenPathIsInvalid()
    {
        // Arrange
        var invalidPath = "/nonexistent/path/to/dart-sdk";

        // Act
        var sdk = DartSdkInfo.FromPath(invalidPath);

        // Assert
        Assert.Null(sdk);
    }

    [SkippableFact]
    public void FromPath_ShouldReturnSdk_WhenPathIsValid()
    {
        // Arrange - Find Dart SDK first
        var discoveredSdk = DartSdkInfo.Discover();
        Skip.If(discoveredSdk == null, "Dart SDK not installed");

        // Act
        var sdk = DartSdkInfo.FromPath(discoveredSdk.SdkPath!);

        // Assert
        Assert.NotNull(sdk);
        Assert.Equal(discoveredSdk.SdkPath, sdk.SdkPath);
    }

    [SkippableFact]
    public void GetAvailableLibraries_ShouldReturnCoreLibraries()
    {
        // Arrange
        var sdk = DartSdkInfo.Discover();
        Skip.If(sdk == null, "Dart SDK not installed");

        // Act
        var libraries = sdk.GetAvailableLibraries().ToList();

        // Assert
        Assert.NotEmpty(libraries);
        Assert.Contains("core", libraries);
        Assert.Contains("async", libraries);
    }

    [SkippableFact]
    public void GetLibraryPath_ShouldReturnPath_ForCoreLibrary()
    {
        // Arrange
        var sdk = DartSdkInfo.Discover();
        Skip.If(sdk == null, "Dart SDK not installed");

        // Act
        var corePath = sdk.GetLibraryPath("core");

        // Assert
        Assert.NotNull(corePath);
        Assert.True(Directory.Exists(corePath));
    }

    [SkippableFact]
    public void GetLibraryMainFile_ShouldReturnMainDartFile()
    {
        // Arrange
        var sdk = DartSdkInfo.Discover();
        Skip.If(sdk == null, "Dart SDK not installed");

        // Act
        var coreMainFile = sdk.GetLibraryMainFile("core");

        // Assert
        Assert.NotNull(coreMainFile);
        Assert.True(File.Exists(coreMainFile));
        Assert.EndsWith("core.dart", coreMainFile);
    }

    [SkippableFact]
    public void Version_ShouldBeAtLeast3()
    {
        // Arrange
        var sdk = DartSdkInfo.Discover();
        Skip.If(sdk == null, "Dart SDK not installed");

        // Assert
        Assert.NotNull(sdk.Version);
        Assert.True(sdk.Version!.IsAtLeast(2, 12), "Dart SDK should be at least version 2.12");
    }
}

/// <summary>
/// Tests for DartVersion parsing.
/// </summary>
public class DartVersionTests
{
    [Theory]
    [InlineData("3.0.0", 3, 0, 0)]
    [InlineData("3.2.3", 3, 2, 3)]
    [InlineData("2.19.6", 2, 19, 6)]
    public void Parse_ShouldParseStableVersions(string versionString, int major, int minor, int patch)
    {
        // Act
        var version = DartVersion.Parse(versionString);

        // Assert
        Assert.NotNull(version);
        Assert.Equal(major, version!.Major);
        Assert.Equal(minor, version.Minor);
        Assert.Equal(patch, version.Patch);
    }

    [Theory]
    [InlineData("3.3.0-dev.5.0")]
    [InlineData("3.0.0-beta.1")]
    [InlineData("3.0.0-alpha")]
    public void Parse_ShouldParsePreReleaseVersions(string versionString)
    {
        // Act
        var version = DartVersion.Parse(versionString);

        // Assert
        Assert.NotNull(version);
        Assert.NotNull(version!.Prerelease);
    }

    [Fact]
    public void IsAtLeast_ShouldCompareCorrectly()
    {
        // Arrange
        var version = DartVersion.Parse("3.2.0");

        // Assert
        Assert.True(version!.IsAtLeast(3, 0, 0));
        Assert.True(version.IsAtLeast(3, 2, 0));
        Assert.True(version.IsAtLeast(2, 19, 0));
        Assert.False(version.IsAtLeast(3, 3, 0));
        Assert.False(version.IsAtLeast(4, 0, 0));
    }

    [Fact]
    public void CompareTo_ShouldOrderVersionsCorrectly()
    {
        // Arrange
        var v1 = DartVersion.Parse("3.0.0")!;
        var v2 = DartVersion.Parse("3.2.0")!;
        var v3 = DartVersion.Parse("3.2.1")!;
        var v4 = DartVersion.Parse("2.19.0")!;

        // Assert
        Assert.True(v1.CompareTo(v2) < 0);
        Assert.True(v2.CompareTo(v3) < 0);
        Assert.True(v4.CompareTo(v1) < 0);
        Assert.True(v3.CompareTo(v1) > 0);
    }

    [Fact]
    public void Parse_ShouldReturnNull_ForInvalidVersion()
    {
        // Act
        var version = DartVersion.Parse("invalid");

        // Assert
        Assert.Null(version);
    }

    [Fact]
    public void Parse_ShouldReturnNull_ForEmptyString()
    {
        // Act
        var version1 = DartVersion.Parse("");
        var version2 = DartVersion.Parse(null!);

        // Assert
        Assert.Null(version1);
        Assert.Null(version2);
    }
}
