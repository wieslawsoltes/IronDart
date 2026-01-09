// Copyright (c) IronDart Contributors. All rights reserved.
// Licensed under the Apache License, Version 2.0.

namespace IronDart.Kernel;

/// <summary>
/// Represents a Dart library.
/// </summary>
public sealed class Library : NamedNode
{
    /// <summary>
    /// Gets the import URI of this library (e.g., "dart:core", "package:myapp/main.dart").
    /// </summary>
    public Uri ImportUri { get; }

    /// <summary>
    /// Gets the file URI where this library is defined.
    /// </summary>
    public Uri? FileUri { get; internal set; }

    /// <summary>
    /// Gets whether this library is synthetic (generated).
    /// </summary>
    public bool IsSynthetic { get; internal set; }

    /// <summary>
    /// Gets the language version of this library.
    /// </summary>
    public LanguageVersion? LanguageVersion { get; internal set; }

    /// <summary>
    /// Gets the classes defined in this library.
    /// </summary>
    public List<Class> Classes { get; } = new();

    /// <summary>
    /// Gets the extensions defined in this library.
    /// </summary>
    public List<Extension> Extensions { get; } = new();

    /// <summary>
    /// Gets the top-level procedures (functions) in this library.
    /// </summary>
    public List<Procedure> Procedures { get; } = new();

    /// <summary>
    /// Gets the top-level fields in this library.
    /// </summary>
    public List<Field> Fields { get; } = new();

    /// <summary>
    /// Gets the typedefs in this library.
    /// </summary>
    public List<Typedef> Typedefs { get; } = new();

    /// <summary>
    /// Gets the library dependencies (imports and exports).
    /// </summary>
    public List<LibraryDependency> Dependencies { get; } = new();

    /// <summary>
    /// Gets the library parts.
    /// </summary>
    public List<LibraryPart> Parts { get; } = new();

    /// <summary>
    /// Gets the annotations on this library.
    /// </summary>
    public List<Expression> Annotations { get; } = new();

    public Library(Uri importUri, string? name = null) : base(name)
    {
        ImportUri = importUri;
    }

    public override void Accept(TreeVisitor visitor) => visitor.VisitLibrary(this);
    public override T Accept<T>(TreeVisitor<T> visitor) => visitor.VisitLibrary(this);
}

/// <summary>
/// Represents a Dart language version.
/// </summary>
public readonly struct LanguageVersion
{
    public int Major { get; }
    public int Minor { get; }

    public LanguageVersion(int major, int minor)
    {
        Major = major;
        Minor = minor;
    }

    public override string ToString() => $"{Major}.{Minor}";
}

/// <summary>
/// Represents a library import or export dependency.
/// </summary>
public sealed class LibraryDependency
{
    /// <summary>
    /// Gets whether this is an import (true) or export (false).
    /// </summary>
    public bool IsImport { get; }

    /// <summary>
    /// Gets whether this is a deferred import.
    /// </summary>
    public bool IsDeferred { get; internal set; }

    /// <summary>
    /// Gets the imported/exported library.
    /// </summary>
    public Library? TargetLibrary { get; internal set; }

    /// <summary>
    /// Gets the import prefix name, if any.
    /// </summary>
    public string? Name { get; internal set; }

    /// <summary>
    /// Gets the show combinators.
    /// </summary>
    public List<string> Show { get; } = new();

    /// <summary>
    /// Gets the hide combinators.
    /// </summary>
    public List<string> Hide { get; } = new();

    public LibraryDependency(bool isImport)
    {
        IsImport = isImport;
    }
}

/// <summary>
/// Represents a library part directive.
/// </summary>
public sealed class LibraryPart
{
    /// <summary>
    /// Gets the URI of the part file.
    /// </summary>
    public Uri PartUri { get; }

    public LibraryPart(Uri partUri)
    {
        PartUri = partUri;
    }
}
