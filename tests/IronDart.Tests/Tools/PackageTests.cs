// Copyright (c) IronDart Contributors. All rights reserved.
// Licensed under the MIT License.

using IronDart.Tools.Packages;
using Xunit;

namespace IronDart.Tests.Tools;

/// <summary>
/// Tests for pubspec.yaml parsing.
/// </summary>
public class PubSpecTests
{
    [Fact]
    public void Parse_SimplePubspec_ParsesCorrectly()
    {
        var yaml = @"
name: my_package
description: 'A sample Dart package'
version: 1.0.0
homepage: https://example.com

environment:
  sdk: '>=3.0.0 <4.0.0'

dependencies:
  http: ^1.0.0
  path: ^1.8.0

dev_dependencies:
  test: ^1.24.0
";

        var pubspec = PubSpec.Parse(yaml);

        Assert.Equal("my_package", pubspec.Name);
        Assert.Equal("A sample Dart package", pubspec.Description);
        Assert.Equal("1.0.0", pubspec.Version);
        Assert.Equal("https://example.com", pubspec.Homepage);
        Assert.NotNull(pubspec.Environment);
        Assert.Equal(">=3.0.0 <4.0.0", pubspec.Environment!.Sdk);
        Assert.Equal(2, pubspec.Dependencies.Count);
        Assert.Contains("http", pubspec.Dependencies.Keys);
        Assert.Contains("path", pubspec.Dependencies.Keys);
        Assert.Single(pubspec.DevDependencies);
        Assert.Contains("test", pubspec.DevDependencies.Keys);
    }

    [Fact]
    public void Parse_MinimalPubspec_ParsesCorrectly()
    {
        var yaml = @"
name: minimal_package
";

        var pubspec = PubSpec.Parse(yaml);

        Assert.Equal("minimal_package", pubspec.Name);
        Assert.Null(pubspec.Description);
        Assert.Null(pubspec.Version);
        Assert.Empty(pubspec.Dependencies);
    }

    [Fact]
    public void ToYaml_RoundTrips_Correctly()
    {
        var original = new PubSpec
        {
            Name = "test_package",
            Description = "A test package",
            Version = "2.0.0",
            Environment = new PubSpecEnvironment { Sdk = ">=3.0.0 <4.0.0" }
        };
        original.Dependencies["http"] = "^1.0.0";
        original.DevDependencies["test"] = "^1.24.0";

        var yaml = original.ToYaml();
        var parsed = PubSpec.Parse(yaml);

        Assert.Equal(original.Name, parsed.Name);
        Assert.Equal(original.Description, parsed.Description);
        Assert.Equal(original.Version, parsed.Version);
        Assert.Single(parsed.Dependencies);
        Assert.Single(parsed.DevDependencies);
    }
}

/// <summary>
/// Tests for version constraint parsing.
/// </summary>
public class VersionConstraintTests
{
    [Theory]
    [InlineData("any", "1.0.0", true)]
    [InlineData("any", "999.0.0", true)]
    [InlineData("^1.0.0", "1.0.0", true)]
    [InlineData("^1.0.0", "1.5.0", true)]
    [InlineData("^1.0.0", "1.9.9", true)]
    [InlineData("^1.0.0", "2.0.0", false)]
    [InlineData("^1.0.0", "0.9.0", false)]
    public void Satisfies_VersionConstraints(string constraint, string version, bool expected)
    {
        var parsed = VersionConstraint.Parse(constraint);
        Assert.Equal(expected, parsed.Satisfies(version));
    }

    [Fact]
    public void Parse_CaretSyntax_ParsesCorrectly()
    {
        var constraint = VersionConstraint.Parse("^1.2.3");

        Assert.Equal("1.2.3", constraint.MinVersion);
        Assert.True(constraint.MinInclusive);
        Assert.Equal("2.0.0", constraint.MaxVersion);
        Assert.False(constraint.MaxInclusive);
    }

    [Fact]
    public void Parse_RangeSyntax_ParsesCorrectly()
    {
        var constraint = VersionConstraint.Parse(">=1.0.0 <2.0.0");

        Assert.Equal("1.0.0", constraint.MinVersion);
        Assert.True(constraint.MinInclusive);
        Assert.Equal("2.0.0", constraint.MaxVersion);
        Assert.False(constraint.MaxInclusive);
    }

    [Fact]
    public void Parse_AnySyntax_IsAny()
    {
        var constraint = VersionConstraint.Parse("any");
        Assert.True(constraint.IsAny);
    }
}

/// <summary>
/// Tests for semantic version comparison.
/// </summary>
public class VersionComparerTests
{
    private readonly VersionComparer _comparer = new();

    [Theory]
    [InlineData("1.0.0", "1.0.0", 0)]
    [InlineData("1.0.0", "2.0.0", -1)]
    [InlineData("2.0.0", "1.0.0", 1)]
    [InlineData("1.1.0", "1.0.0", 1)]
    [InlineData("1.0.1", "1.0.0", 1)]
    [InlineData("1.0.0", "1.0.1", -1)]
    [InlineData("10.0.0", "9.0.0", 1)]
    [InlineData("1.10.0", "1.9.0", 1)]
    public void Compare_VersionStrings_ReturnsCorrectOrder(string x, string y, int expected)
    {
        var result = _comparer.Compare(x, y);
        
        if (expected == 0)
            Assert.Equal(0, result);
        else if (expected < 0)
            Assert.True(result < 0);
        else
            Assert.True(result > 0);
    }

    [Fact]
    public void Compare_WithPrerelease_IgnoresPrerelease()
    {
        // Prerelease suffix should be stripped for comparison
        var result = _comparer.Compare("1.0.0-beta", "1.0.0");
        Assert.Equal(0, result);
    }

    [Fact]
    public void Compare_WithBuildMetadata_IgnoresMetadata()
    {
        var result = _comparer.Compare("1.0.0+build.123", "1.0.0");
        Assert.Equal(0, result);
    }
}

/// <summary>
/// Tests for the package cache.
/// </summary>
public class PackageCacheTests
{
    [Fact]
    public void GetDefaultCacheDirectory_ReturnsPath()
    {
        var path = PackageCache.GetDefaultCacheDirectory();
        Assert.NotEmpty(path);
    }

    [Fact]
    public void GetCacheSize_ReturnsZeroOrMore()
    {
        var cache = new PackageCache();
        var size = cache.GetCacheSize();
        Assert.True(size >= 0);
    }

    [Fact]
    public void GetFormattedCacheSize_ReturnsFormattedString()
    {
        var cache = new PackageCache();
        var formatted = cache.GetFormattedCacheSize();
        Assert.NotEmpty(formatted);
        Assert.Matches(@"^\d+\.?\d*\s+(B|KB|MB|GB)$", formatted);
    }

    [Fact]
    public void GetPackagePath_ReturnsExpectedPath()
    {
        var cache = new PackageCache();
        var path = cache.GetPackagePath("http", "1.0.0");
        Assert.Contains("http-1.0.0", path);
    }

    [Fact]
    public void IsPackageCached_ReturnsFalse_ForNonExistentPackage()
    {
        var cache = new PackageCache();
        var result = cache.IsPackageCached("nonexistent_package_xyz", "9.9.9");
        Assert.False(result);
    }
}

/// <summary>
/// Tests for lock file parsing.
/// </summary>
public class LockFileTests
{
    [Fact]
    public void Parse_SimpleLockFile_ParsesCorrectly()
    {
        var content = @"
# Generated by pub
packages:
  http:
    dependency: ""direct main""
    source: hosted
    version: ""1.0.0""
  path:
    dependency: ""direct main""
    source: hosted
    version: ""1.8.3""
sdks:
  dart: "">=3.0.0 <4.0.0""
";

        var lockFile = LockFile.Parse(content);

        Assert.Equal(2, lockFile.Packages.Count);
        Assert.Contains("http", lockFile.Packages.Keys);
        Assert.Contains("path", lockFile.Packages.Keys);
        Assert.Equal("1.0.0", lockFile.Packages["http"].Version);
        Assert.Equal("hosted", lockFile.Packages["http"].Source);
        Assert.Single(lockFile.Sdks);
        Assert.Equal(">=3.0.0 <4.0.0", lockFile.Sdks["dart"]);
    }

    [Fact]
    public void ToYaml_GeneratesValidYaml()
    {
        var lockFile = new LockFile();
        lockFile.Packages["test"] = new LockedPackage
        {
            Name = "test",
            Version = "1.24.0",
            Source = "hosted",
            Dependency = "direct dev"
        };
        lockFile.Sdks["dart"] = ">=3.0.0 <4.0.0";

        var yaml = lockFile.ToYaml();

        Assert.Contains("packages:", yaml);
        Assert.Contains("test:", yaml);
        Assert.Contains("1.24.0", yaml);
        Assert.Contains("sdks:", yaml);
    }

    [Fact]
    public void FromResolution_CreatesLockFile()
    {
        var resolution = new PackageResolution();
        resolution.Packages["http"] = new Package
        {
            Name = "http",
            Version = "1.0.0",
            Source = PackageSource.Hosted,
            IsDevDependency = false
        };

        var lockFile = LockFile.FromResolution(resolution);

        Assert.Single(lockFile.Packages);
        Assert.Equal("http", lockFile.Packages["http"].Name);
    }
}
