// Copyright (c) IronDart Contributors. All rights reserved.
// Licensed under the Apache License, Version 2.0.

using IronDart.Kernel;

namespace IronDart.Backend.TypeSystem;

/// <summary>
/// Resolves Dart types from the Kernel AST.
/// Provides type inference and lookup capabilities.
/// </summary>
public class DartTypeResolver
{
    private readonly Component _component;
    private readonly Dictionary<string, Class> _classCache = new();
    private readonly Dictionary<string, Typedef> _typedefCache = new();
    
    /// <summary>
    /// Well-known dart:core classes by name.
    /// </summary>
    private Class? _objectClass;
    private Class? _intClass;
    private Class? _doubleClass;
    private Class? _numClass;
    private Class? _boolClass;
    private Class? _stringClass;
    private Class? _listClass;
    private Class? _mapClass;
    private Class? _setClass;
    private Class? _iterableClass;
    private Class? _futureClass;
    private Class? _streamClass;

    public DartTypeResolver(Component component)
    {
        _component = component;
        BuildCaches();
    }

    #region Well-Known Types

    /// <summary>Gets the Object class.</summary>
    public Class? ObjectClass => _objectClass;

    /// <summary>Gets the int class.</summary>
    public Class? IntClass => _intClass;

    /// <summary>Gets the double class.</summary>
    public Class? DoubleClass => _doubleClass;

    /// <summary>Gets the num class.</summary>
    public Class? NumClass => _numClass;

    /// <summary>Gets the bool class.</summary>
    public Class? BoolClass => _boolClass;

    /// <summary>Gets the String class.</summary>
    public Class? StringClass => _stringClass;

    /// <summary>Gets the List class.</summary>
    public Class? ListClass => _listClass;

    /// <summary>Gets the Map class.</summary>
    public Class? MapClass => _mapClass;

    /// <summary>Gets the Set class.</summary>
    public Class? SetClass => _setClass;

    /// <summary>Gets the Iterable class.</summary>
    public Class? IterableClass => _iterableClass;

    /// <summary>Gets the Future class.</summary>
    public Class? FutureClass => _futureClass;

    /// <summary>Gets the Stream class.</summary>
    public Class? StreamClass => _streamClass;

    #endregion

    #region Cache Building

    private void BuildCaches()
    {
        foreach (var library in _component.Libraries)
        {
            var libraryUri = library.ImportUri?.ToString() ?? "";

            foreach (var cls in library.Classes)
            {
                var canonicalName = $"{libraryUri}::{cls.Name}";
                _classCache[canonicalName] = cls;
                
                // Also cache by simple name for common lookups
                if (!string.IsNullOrEmpty(cls.Name))
                {
                    _classCache.TryAdd(cls.Name, cls);
                }

                // Cache well-known types
                if (libraryUri == "dart:core")
                {
                    CacheCoreClass(cls);
                }
                else if (libraryUri == "dart:async")
                {
                    CacheAsyncClass(cls);
                }
            }

            foreach (var typedef in library.Typedefs)
            {
                var canonicalName = $"{libraryUri}::{typedef.Name}";
                _typedefCache[canonicalName] = typedef;
            }
        }
    }

    private void CacheCoreClass(Class cls)
    {
        switch (cls.Name)
        {
            case "Object": _objectClass = cls; break;
            case "int": _intClass = cls; break;
            case "double": _doubleClass = cls; break;
            case "num": _numClass = cls; break;
            case "bool": _boolClass = cls; break;
            case "String": _stringClass = cls; break;
            case "List": _listClass = cls; break;
            case "Map": _mapClass = cls; break;
            case "Set": _setClass = cls; break;
            case "Iterable": _iterableClass = cls; break;
        }
    }

    private void CacheAsyncClass(Class cls)
    {
        switch (cls.Name)
        {
            case "Future": _futureClass = cls; break;
            case "Stream": _streamClass = cls; break;
        }
    }

    #endregion

    #region Class Resolution

    /// <summary>
    /// Resolves a class by its canonical name (library::className).
    /// </summary>
    public Class? ResolveClass(string canonicalName)
    {
        return _classCache.GetValueOrDefault(canonicalName);
    }

    /// <summary>
    /// Resolves a class by library URI and class name.
    /// </summary>
    public Class? ResolveClass(string libraryUri, string className)
    {
        return ResolveClass($"{libraryUri}::{className}");
    }

    /// <summary>
    /// Resolves a class by simple name (first match wins).
    /// </summary>
    public Class? ResolveClassByName(string className)
    {
        return _classCache.GetValueOrDefault(className);
    }

    /// <summary>
    /// Resolves a typedef by its canonical name.
    /// </summary>
    public Typedef? ResolveTypedef(string canonicalName)
    {
        return _typedefCache.GetValueOrDefault(canonicalName);
    }

    #endregion

    #region Type Creation

    /// <summary>
    /// Creates an InterfaceType for a well-known class.
    /// </summary>
    public InterfaceType? CreateInterfaceType(Class? cls, Nullability nullability = Nullability.NonNullable)
    {
        if (cls == null) return null;
        return new InterfaceType(cls, nullability);
    }

    /// <summary>
    /// Creates a List&lt;T&gt; type.
    /// </summary>
    public InterfaceType? CreateListType(DartType elementType, Nullability nullability = Nullability.NonNullable)
    {
        if (_listClass == null) return null;
        return new InterfaceType(_listClass, new[] { elementType }, nullability);
    }

    /// <summary>
    /// Creates a Map&lt;K, V&gt; type.
    /// </summary>
    public InterfaceType? CreateMapType(DartType keyType, DartType valueType, Nullability nullability = Nullability.NonNullable)
    {
        if (_mapClass == null) return null;
        return new InterfaceType(_mapClass, new[] { keyType, valueType }, nullability);
    }

    /// <summary>
    /// Creates a Set&lt;T&gt; type.
    /// </summary>
    public InterfaceType? CreateSetType(DartType elementType, Nullability nullability = Nullability.NonNullable)
    {
        if (_setClass == null) return null;
        return new InterfaceType(_setClass, new[] { elementType }, nullability);
    }

    /// <summary>
    /// Creates a Future&lt;T&gt; type.
    /// </summary>
    public InterfaceType? CreateFutureType(DartType valueType, Nullability nullability = Nullability.NonNullable)
    {
        if (_futureClass == null) return null;
        return new InterfaceType(_futureClass, new[] { valueType }, nullability);
    }

    /// <summary>
    /// Creates a Stream&lt;T&gt; type.
    /// </summary>
    public InterfaceType? CreateStreamType(DartType elementType, Nullability nullability = Nullability.NonNullable)
    {
        if (_streamClass == null) return null;
        return new InterfaceType(_streamClass, new[] { elementType }, nullability);
    }

    /// <summary>
    /// Creates the int type.
    /// </summary>
    public InterfaceType? CreateIntType(Nullability nullability = Nullability.NonNullable)
        => CreateInterfaceType(_intClass, nullability);

    /// <summary>
    /// Creates the double type.
    /// </summary>
    public InterfaceType? CreateDoubleType(Nullability nullability = Nullability.NonNullable)
        => CreateInterfaceType(_doubleClass, nullability);

    /// <summary>
    /// Creates the bool type.
    /// </summary>
    public InterfaceType? CreateBoolType(Nullability nullability = Nullability.NonNullable)
        => CreateInterfaceType(_boolClass, nullability);

    /// <summary>
    /// Creates the String type.
    /// </summary>
    public InterfaceType? CreateStringType(Nullability nullability = Nullability.NonNullable)
        => CreateInterfaceType(_stringClass, nullability);

    /// <summary>
    /// Creates the Object type.
    /// </summary>
    public InterfaceType? CreateObjectType(Nullability nullability = Nullability.NonNullable)
        => CreateInterfaceType(_objectClass, nullability);

    #endregion

    #region Type Inference

    /// <summary>
    /// Infers the type of an expression.
    /// </summary>
    public DartType InferExpressionType(Expression expression)
    {
        return expression switch
        {
            IntLiteral => CreateIntType() ?? DartType.Dynamic,
            DoubleLiteral => CreateDoubleType() ?? DartType.Dynamic,
            BoolLiteral => CreateBoolType() ?? DartType.Dynamic,
            StringLiteral => CreateStringType() ?? DartType.Dynamic,
            NullLiteral => DartType.Null,
            
            StringConcatenation => CreateStringType() ?? DartType.Dynamic,
            
            ListLiteral list => list.TypeArgument != null 
                ? (CreateListType(list.TypeArgument) ?? DartType.Dynamic)
                : DartType.Dynamic,
            
            SetLiteral set => set.TypeArgument != null
                ? (CreateSetType(set.TypeArgument) ?? DartType.Dynamic)
                : DartType.Dynamic,
            
            MapLiteral map => map.KeyType != null && map.ValueType != null
                ? (CreateMapType(map.KeyType, map.ValueType) ?? DartType.Dynamic)
                : DartType.Dynamic,
            
            ConditionalExpression cond => InferExpressionType(cond.Then),
            
            VariableGet varGet => varGet.Variable?.Type ?? DartType.Dynamic,
            
            PropertyGet propGet => GetMemberType(propGet.InterfaceTarget) ?? DartType.Dynamic,
            
            MethodInvocation invoc => GetMethodReturnType(invoc),
            
            ConstructorInvocation ctorInvoc => GetConstructorType(ctorInvoc),
            
            StaticInvocation staticInvoc => staticInvoc.Target?.Function?.ReturnType ?? DartType.Dynamic,
            
            AsExpression asExpr => asExpr.Type ?? DartType.Dynamic,
            
            IsExpression => CreateBoolType() ?? DartType.Dynamic,
            
            Not => CreateBoolType() ?? DartType.Dynamic,
            
            LogicalExpression => CreateBoolType() ?? DartType.Dynamic,
            
            ThisExpression thisExpr => GetEnclosingClassType(thisExpr),
            
            AwaitExpression await => UnwrapFutureType(InferExpressionType(await.Operand)),
            
            Throw => DartType.Never,
            
            Rethrow => DartType.Never,
            
            FunctionExpression funcExpr => CreateFunctionType(funcExpr.Function),
            
            Let let => InferExpressionType(let.Body),
            
            BlockExpression block => block.Body.Count > 0 
                ? GetBlockReturnType(block.Body)
                : DartType.Dynamic,
            
            _ => DartType.Dynamic
        };
    }

    private DartType GetMethodReturnType(MethodInvocation invocation)
    {
        if (invocation.InterfaceTarget?.Function?.ReturnType is { } returnType)
            return returnType;
        
        // Handle operator methods
        if (invocation.Name is "+" or "-" or "*" or "/" or "~/" or "%" or "&" or "|" or "^" or "<<" or ">>" or ">>>" or "[]")
        {
            var receiverType = InferExpressionType(invocation.Receiver);
            return receiverType; // Operators usually return the same type
        }
        
        return DartType.Dynamic;
    }

    private DartType GetConstructorType(ConstructorInvocation invocation)
    {
        var ctor = invocation.Target;
        if (ctor?.EnclosingClass != null)
        {
            return new InterfaceType(ctor.EnclosingClass, Nullability.NonNullable);
        }
        return DartType.Dynamic;
    }

    private DartType GetEnclosingClassType(ThisExpression thisExpr)
    {
        // Walk up the tree to find enclosing class
        Node? current = thisExpr.Parent;
        while (current != null)
        {
            if (current is Class cls)
                return new InterfaceType(cls, Nullability.NonNullable);
            current = current.Parent;
        }
        return DartType.Dynamic;
    }

    private DartType UnwrapFutureType(DartType type)
    {
        if (type is InterfaceType interfaceType && interfaceType.Class?.Name == "Future")
        {
            if (interfaceType.TypeArguments.Count > 0)
                return interfaceType.TypeArguments[0];
        }
        if (type is FutureOrType futureOr)
        {
            return futureOr.TypeArgument;
        }
        return type;
    }

    private FunctionType CreateFunctionType(FunctionNode? function)
    {
        if (function == null) return new FunctionType();
        
        var funcType = new FunctionType
        {
            ReturnType = function.ReturnType ?? DartType.Dynamic,
            RequiredParameterCount = function.RequiredParameterCount
        };
        
        foreach (var param in function.PositionalParameters)
        {
            funcType.PositionalParameters.Add(param.Type ?? DartType.Dynamic);
        }
        
        foreach (var param in function.NamedParameters)
        {
            funcType.NamedParameters.Add(new NamedType(
                param.Name ?? "", 
                param.Type ?? DartType.Dynamic,
                param.IsRequired));
        }
        
        return funcType;
    }

    private DartType? GetMemberType(Member? member)
    {
        return member switch
        {
            Field field => field.Type,
            Procedure proc => proc.Function?.ReturnType,
            _ => null
        };
    }

    private DartType GetBlockReturnType(IList<Statement> statements)
    {
        // Find the last return statement
        foreach (var stmt in statements.Reverse())
        {
            if (stmt is ReturnStatement ret && ret.Expression != null)
                return InferExpressionType(ret.Expression);
            
            if (stmt is ExpressionStatement exprStmt)
                return InferExpressionType(exprStmt.Expression);
        }
        return DartType.Void;
    }

    #endregion

    #region Type Relationships

    /// <summary>
    /// Checks if a type is a subtype of another type.
    /// </summary>
    public bool IsSubtypeOf(DartType subtype, DartType supertype)
    {
        // Same type
        if (ReferenceEquals(subtype, supertype)) return true;
        
        // Dynamic/Object is supertype of everything
        if (supertype is DynamicType) return true;
        if (supertype is InterfaceType st && st.Class?.Name == "Object") return true;
        
        // Never is subtype of everything
        if (subtype is NeverType) return true;
        
        // Null is subtype of nullable types
        if (subtype is NullType && supertype.Nullability == Nullability.Nullable) return true;
        
        // Check interface type hierarchy
        if (subtype is InterfaceType subInterface && supertype is InterfaceType superInterface)
        {
            return IsClassSubtypeOf(subInterface.Class, superInterface.Class);
        }
        
        return false;
    }

    private bool IsClassSubtypeOf(Class? subclass, Class? superclass)
    {
        if (subclass == null || superclass == null) return false;
        if (subclass == superclass) return true;
        
        // Check supertype
        if (subclass.SuperType is InterfaceType superType)
        {
            if (IsClassSubtypeOf(superType.Class, superclass))
                return true;
        }
        
        // Check implemented interfaces
        foreach (var impl in subclass.ImplementedTypes)
        {
            if (impl is InterfaceType implInterface)
            {
                if (IsClassSubtypeOf(implInterface.Class, superclass))
                    return true;
            }
        }
        
        return false;
    }

    /// <summary>
    /// Gets the least upper bound (LUB) of two types.
    /// </summary>
    public DartType GetLeastUpperBound(DartType type1, DartType type2)
    {
        if (IsSubtypeOf(type1, type2)) return type2;
        if (IsSubtypeOf(type2, type1)) return type1;
        
        // Find common ancestor
        if (type1 is InterfaceType it1 && type2 is InterfaceType it2)
        {
            var ancestors1 = GetAncestors(it1.Class);
            var ancestors2 = GetAncestors(it2.Class);
            
            foreach (var ancestor in ancestors1)
            {
                if (ancestors2.Contains(ancestor))
                {
                    return new InterfaceType(ancestor, Nullability.NonNullable);
                }
            }
        }
        
        // Fall back to Object
        return CreateObjectType() ?? DartType.Dynamic;
    }

    private HashSet<Class> GetAncestors(Class? cls)
    {
        var ancestors = new HashSet<Class>();
        if (cls == null) return ancestors;
        
        var queue = new Queue<Class>();
        queue.Enqueue(cls);
        
        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            if (ancestors.Add(current))
            {
                if (current.SuperType is InterfaceType superType && superType.Class != null)
                {
                    queue.Enqueue(superType.Class);
                }
                
                foreach (var impl in current.ImplementedTypes)
                {
                    if (impl is InterfaceType implType && implType.Class != null)
                    {
                        queue.Enqueue(implType.Class);
                    }
                }
            }
        }
        
        return ancestors;
    }

    #endregion

    #region Type Utilities

    /// <summary>
    /// Checks if a type is nullable.
    /// </summary>
    public static bool IsNullable(DartType type)
    {
        return type.Nullability == Nullability.Nullable || 
               type is NullType || 
               type is DynamicType;
    }

    /// <summary>
    /// Makes a type nullable if it isn't already.
    /// </summary>
    public static DartType MakeNullable(DartType type)
    {
        if (type.Nullability == Nullability.Nullable)
            return type;
        return type.WithNullability(Nullability.Nullable);
    }

    /// <summary>
    /// Makes a type non-nullable if it isn't already.
    /// </summary>
    public static DartType MakeNonNullable(DartType type)
    {
        if (type.Nullability == Nullability.NonNullable)
            return type;
        return type.WithNullability(Nullability.NonNullable);
    }

    /// <summary>
    /// Gets the underlying type if nullable (T? → T).
    /// </summary>
    public static DartType UnwrapNullable(DartType type)
    {
        if (type.Nullability == Nullability.Nullable)
            return type.WithNullability(Nullability.NonNullable);
        return type;
    }

    /// <summary>
    /// Checks if a type is a function type.
    /// </summary>
    public static bool IsFunctionType(DartType type)
    {
        return type is FunctionType || 
               (type is InterfaceType it && it.Class?.Name == "Function");
    }

    /// <summary>
    /// Checks if a type is an async type (Future or FutureOr).
    /// </summary>
    public static bool IsAsyncType(DartType type)
    {
        if (type is FutureOrType) return true;
        if (type is InterfaceType it && it.Class?.Name is "Future" or "FutureOr")
            return true;
        return false;
    }

    /// <summary>
    /// Checks if a type is a collection type (List, Set, Map, Iterable).
    /// </summary>
    public static bool IsCollectionType(DartType type)
    {
        if (type is not InterfaceType it) return false;
        return it.Class?.Name is "List" or "Set" or "Map" or "Iterable";
    }

    #endregion
}
