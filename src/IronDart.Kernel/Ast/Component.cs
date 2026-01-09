// Copyright (c) IronDart Contributors. All rights reserved.
// Licensed under the Apache License, Version 2.0.

namespace IronDart.Kernel;

/// <summary>
/// Represents a Dart Kernel component - the top-level unit containing libraries.
/// A component is typically loaded from a .dill file.
/// </summary>
public sealed class Component
{
    /// <summary>
    /// Magic number identifying a Kernel binary file: 0x90ABCDEF
    /// </summary>
    public const uint MagicNumber = 0x90ABCDEF;

    /// <summary>
    /// Gets the format version of this component.
    /// </summary>
    public int FormatVersion { get; internal set; }

    /// <summary>
    /// Gets the SDK hash that produced this component.
    /// This is a 10-character string identifying the Dart SDK version.
    /// </summary>
    public string? SdkHash { get; internal set; }

    /// <summary>
    /// Gets the list of libraries in this component.
    /// </summary>
    public List<Library> Libraries { get; } = new();

    /// <summary>
    /// Gets the constants table for this component.
    /// </summary>
    public List<Constant> Constants { get; } = new();

    /// <summary>
    /// Gets the string table used for name references.
    /// </summary>
    public List<string> StringTable { get; } = new();

    /// <summary>
    /// Gets the URI table used for source references.
    /// </summary>
    public List<Uri> UriTable { get; } = new();

    /// <summary>
    /// Gets the source table mapping URIs to source text.
    /// </summary>
    public Dictionary<Uri, Source> Sources { get; } = new();

    /// <summary>
    /// Gets the main method entry point, if any.
    /// </summary>
    public Procedure? MainMethod { get; internal set; }

    /// <summary>
    /// Gets the non-nullable mode for this component.
    /// </summary>
    public NonNullableMode NonNullableMode { get; internal set; }

    /// <summary>
    /// Creates an empty component.
    /// </summary>
    public Component()
    {
    }

    /// <summary>
    /// Finds a library by its import URI.
    /// </summary>
    public Library? GetLibrary(Uri importUri)
        => Libraries.FirstOrDefault(l => l.ImportUri == importUri);

    /// <summary>
    /// Finds a library by its import URI string.
    /// </summary>
    public Library? GetLibrary(string importUri)
        => GetLibrary(new Uri(importUri));
}

/// <summary>
/// Represents source file information.
/// </summary>
public sealed class Source
{
    /// <summary>
    /// Gets the URI of the source file.
    /// </summary>
    public Uri Uri { get; }

    /// <summary>
    /// Gets the source text content.
    /// </summary>
    public string? Text { get; internal set; }

    /// <summary>
    /// Gets the line starts for the source file.
    /// </summary>
    public int[] LineStarts { get; internal set; } = Array.Empty<int>();

    /// <summary>
    /// Gets the import URI if this is a library file.
    /// </summary>
    public Uri? ImportUri { get; internal set; }

    public Source(Uri uri)
    {
        Uri = uri;
    }
}

/// <summary>
/// Non-nullable by default mode.
/// </summary>
public enum NonNullableMode
{
    Disabled = 0,
    Weak = 1,
    Strong = 2,
}
