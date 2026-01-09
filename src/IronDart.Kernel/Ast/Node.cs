// Copyright (c) IronDart Contributors. All rights reserved.
// Licensed under the Apache License, Version 2.0.

namespace IronDart.Kernel;

/// <summary>
/// Base class for all Kernel AST nodes.
/// </summary>
public abstract class Node
{
    /// <summary>
    /// Gets the parent node in the AST.
    /// </summary>
    public Node? Parent { get; internal set; }

    /// <summary>
    /// Gets or sets the file offset of this node in the source.
    /// </summary>
    public int FileOffset { get; set; } = -1;

    /// <summary>
    /// Accepts a visitor for traversing the AST.
    /// </summary>
    public abstract void Accept(TreeVisitor visitor);

    /// <summary>
    /// Accepts a visitor that returns a result.
    /// </summary>
    public abstract T Accept<T>(TreeVisitor<T> visitor);
}

/// <summary>
/// Base class for nodes that have a name.
/// </summary>
public abstract class NamedNode : Node
{
    /// <summary>
    /// Gets the name of this node.
    /// </summary>
    public string? Name { get; internal set; }

    protected NamedNode(string? name = null)
    {
        Name = name;
    }
}

/// <summary>
/// Base class for class member nodes.
/// </summary>
public abstract class Member : NamedNode
{
    /// <summary>
    /// Gets the containing class, if any.
    /// </summary>
    public Class? EnclosingClass { get; internal set; }

    /// <summary>
    /// Gets the containing library.
    /// </summary>
    public Library? EnclosingLibrary { get; internal set; }

    /// <summary>
    /// Gets whether this member is static.
    /// </summary>
    public bool IsStatic { get; internal set; }

    /// <summary>
    /// Gets whether this member is abstract.
    /// </summary>
    public bool IsAbstract { get; internal set; }

    /// <summary>
    /// Gets whether this member is external.
    /// </summary>
    public bool IsExternal { get; internal set; }

    /// <summary>
    /// Gets the file URI where this member is defined.
    /// </summary>
    public Uri? FileUri { get; internal set; }

    /// <summary>
    /// Gets the annotations on this member.
    /// </summary>
    public List<Expression> Annotations { get; } = new();

    protected Member(string? name = null) : base(name)
    {
    }
}

/// <summary>
/// Reference to a member by canonical name.
/// </summary>
public sealed class CanonicalName
{
    /// <summary>
    /// Gets the parent canonical name.
    /// </summary>
    public CanonicalName? Parent { get; }

    /// <summary>
    /// Gets the name component.
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// Gets the referenced node, if resolved.
    /// </summary>
    public NamedNode? Reference { get; internal set; }

    public CanonicalName(CanonicalName? parent, string name)
    {
        Parent = parent;
        Name = name;
    }

    /// <summary>
    /// Gets the full canonical name path.
    /// </summary>
    public string GetFullName()
    {
        if (Parent == null)
            return Name;
        return $"{Parent.GetFullName()}::{Name}";
    }

    public override string ToString() => GetFullName();
}
