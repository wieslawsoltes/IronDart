// Copyright (c) IronDart Contributors. All rights reserved.
// Licensed under the Apache License, Version 2.0.

using System.Reflection;
using System.Reflection.Emit;
using IronDart.Kernel;

namespace IronDart.Backend.TypeSystem;

/// <summary>
/// Handles mapping of Dart generic types to .NET generic types.
/// </summary>
public class GenericTypeMapper
{
    private readonly TypeMapper _typeMapper;
    private readonly Stack<Dictionary<TypeParameter, Type>> _typeParameterScopes = new();

    public GenericTypeMapper(TypeMapper typeMapper)
    {
        _typeMapper = typeMapper;
    }

    #region Type Parameter Scope Management

    /// <summary>
    /// Pushes a new type parameter scope for a generic class or method.
    /// </summary>
    public void PushScope()
    {
        _typeParameterScopes.Push(new Dictionary<TypeParameter, Type>());
    }

    /// <summary>
    /// Pops the current type parameter scope.
    /// </summary>
    public void PopScope()
    {
        if (_typeParameterScopes.Count > 0)
            _typeParameterScopes.Pop();
    }

    /// <summary>
    /// Registers a type parameter mapping in the current scope.
    /// </summary>
    public void RegisterTypeParameter(TypeParameter dartParam, GenericTypeParameterBuilder netParam)
    {
        if (_typeParameterScopes.Count > 0)
        {
            _typeParameterScopes.Peek()[dartParam] = netParam;
        }
        _typeMapper.RegisterTypeParameter(dartParam, netParam);
    }

    /// <summary>
    /// Resolves a type parameter to its .NET type.
    /// </summary>
    public Type? ResolveTypeParameter(TypeParameter dartParam)
    {
        foreach (var scope in _typeParameterScopes)
        {
            if (scope.TryGetValue(dartParam, out var type))
                return type;
        }
        return null;
    }

    /// <summary>
    /// Clears all type parameter scopes.
    /// </summary>
    public void ClearScopes()
    {
        _typeParameterScopes.Clear();
        _typeMapper.ClearTypeParameters();
    }

    #endregion

    #region Generic Class Definition

    /// <summary>
    /// Defines generic type parameters for a TypeBuilder.
    /// </summary>
    public GenericTypeParameterBuilder[] DefineTypeParameters(
        TypeBuilder typeBuilder,
        IList<TypeParameter> dartTypeParams)
    {
        if (dartTypeParams.Count == 0)
            return Array.Empty<GenericTypeParameterBuilder>();

        var names = dartTypeParams.Select(p => p.Name ?? $"T{dartTypeParams.IndexOf(p)}").ToArray();
        var builders = typeBuilder.DefineGenericParameters(names);

        PushScope();

        for (int i = 0; i < dartTypeParams.Count; i++)
        {
            var dartParam = dartTypeParams[i];
            var netParam = builders[i];

            RegisterTypeParameter(dartParam, netParam);
            ApplyTypeParameterConstraints(dartParam, netParam);
        }

        return builders;
    }

    /// <summary>
    /// Defines generic type parameters for a MethodBuilder.
    /// </summary>
    public GenericTypeParameterBuilder[] DefineMethodTypeParameters(
        MethodBuilder methodBuilder,
        IList<TypeParameter> dartTypeParams)
    {
        if (dartTypeParams.Count == 0)
            return Array.Empty<GenericTypeParameterBuilder>();

        var names = dartTypeParams.Select(p => p.Name ?? $"T{dartTypeParams.IndexOf(p)}").ToArray();
        var builders = methodBuilder.DefineGenericParameters(names);

        PushScope();

        for (int i = 0; i < dartTypeParams.Count; i++)
        {
            var dartParam = dartTypeParams[i];
            var netParam = builders[i];

            RegisterTypeParameter(dartParam, netParam);
            ApplyTypeParameterConstraints(dartParam, netParam);
        }

        return builders;
    }

    /// <summary>
    /// Applies Dart type parameter constraints to a .NET generic type parameter.
    /// </summary>
    private void ApplyTypeParameterConstraints(TypeParameter dartParam, GenericTypeParameterBuilder netParam)
    {
        var attributes = GenericParameterAttributes.None;
        Type? baseTypeConstraint = null;
        var interfaceConstraints = new List<Type>();

        // Process bound
        if (dartParam.Bound != null)
        {
            var boundType = _typeMapper.MapType(dartParam.Bound);

            if (boundType.IsClass && boundType != typeof(object))
            {
                baseTypeConstraint = boundType;
            }
            else if (boundType.IsInterface)
            {
                interfaceConstraints.Add(boundType);
            }
        }

        // Variance (Dart 3.0 declaration-site variance)
        if (dartParam.Variance == Variance.Covariant)
        {
            attributes |= GenericParameterAttributes.Covariant;
        }
        else if (dartParam.Variance == Variance.Contravariant)
        {
            attributes |= GenericParameterAttributes.Contravariant;
        }

        // Apply attributes
        if (attributes != GenericParameterAttributes.None)
        {
            netParam.SetGenericParameterAttributes(attributes);
        }

        // Apply base type constraint
        if (baseTypeConstraint != null)
        {
            netParam.SetBaseTypeConstraint(baseTypeConstraint);
        }

        // Apply interface constraints
        if (interfaceConstraints.Count > 0)
        {
            netParam.SetInterfaceConstraints(interfaceConstraints.ToArray());
        }
    }

    #endregion

    #region Generic Type Instantiation

    /// <summary>
    /// Instantiates a generic type with the given type arguments.
    /// </summary>
    public Type InstantiateGenericType(Type genericTypeDefinition, IList<DartType> typeArguments)
    {
        if (!genericTypeDefinition.IsGenericTypeDefinition)
            return genericTypeDefinition;

        if (typeArguments.Count == 0)
            return genericTypeDefinition;

        var expectedCount = genericTypeDefinition.GetGenericArguments().Length;
        if (typeArguments.Count != expectedCount)
        {
            // Try to fill in missing type args with object
            var adjustedArgs = new Type[expectedCount];
            for (int i = 0; i < expectedCount; i++)
            {
                adjustedArgs[i] = i < typeArguments.Count 
                    ? _typeMapper.MapType(typeArguments[i])
                    : typeof(object);
            }
            return genericTypeDefinition.MakeGenericType(adjustedArgs);
        }

        var netTypeArgs = typeArguments.Select(t => _typeMapper.MapType(t)).ToArray();
        return genericTypeDefinition.MakeGenericType(netTypeArgs);
    }

    /// <summary>
    /// Instantiates a generic method with the given type arguments.
    /// </summary>
    public MethodInfo InstantiateGenericMethod(MethodInfo genericMethodDefinition, IList<DartType> typeArguments)
    {
        if (!genericMethodDefinition.IsGenericMethodDefinition)
            return genericMethodDefinition;

        if (typeArguments.Count == 0)
            return genericMethodDefinition;

        var expectedCount = genericMethodDefinition.GetGenericArguments().Length;
        if (typeArguments.Count != expectedCount)
        {
            var adjustedArgs = new Type[expectedCount];
            for (int i = 0; i < expectedCount; i++)
            {
                adjustedArgs[i] = i < typeArguments.Count 
                    ? _typeMapper.MapType(typeArguments[i])
                    : typeof(object);
            }
            return genericMethodDefinition.MakeGenericMethod(adjustedArgs);
        }

        var netTypeArgs = typeArguments.Select(t => _typeMapper.MapType(t)).ToArray();
        return genericMethodDefinition.MakeGenericMethod(netTypeArgs);
    }

    #endregion

    #region Type Substitution

    /// <summary>
    /// Substitutes type parameters in a type with concrete types.
    /// </summary>
    public DartType SubstituteTypeParameters(
        DartType type,
        IReadOnlyDictionary<TypeParameter, DartType> substitutions)
    {
        return type switch
        {
            TypeParameterType tpt when substitutions.TryGetValue(tpt.Parameter, out var subst) 
                => subst.WithNullability(CombineNullability(subst.Nullability, tpt.Nullability)),
            
            InterfaceType it => SubstituteInterfaceType(it, substitutions),
            FunctionType ft => SubstituteFunctionType(ft, substitutions),
            TypedefType tdt => SubstituteTypedefType(tdt, substitutions),
            RecordType rt => SubstituteRecordType(rt, substitutions),
            FutureOrType fot => new FutureOrType(
                SubstituteTypeParameters(fot.TypeArgument, substitutions),
                fot.Nullability),
            
            _ => type
        };
    }

    private InterfaceType SubstituteInterfaceType(
        InterfaceType type,
        IReadOnlyDictionary<TypeParameter, DartType> substitutions)
    {
        if (type.TypeArguments.Count == 0)
            return type;

        var newArgs = type.TypeArguments
            .Select(t => SubstituteTypeParameters(t, substitutions))
            .ToList();

        return new InterfaceType(type.Class, newArgs, type.Nullability);
    }

    private FunctionType SubstituteFunctionType(
        FunctionType type,
        IReadOnlyDictionary<TypeParameter, DartType> substitutions)
    {
        var newType = new FunctionType(type.Nullability)
        {
            ReturnType = SubstituteTypeParameters(type.ReturnType, substitutions),
            RequiredParameterCount = type.RequiredParameterCount
        };

        foreach (var param in type.PositionalParameters)
        {
            newType.PositionalParameters.Add(SubstituteTypeParameters(param, substitutions));
        }

        foreach (var named in type.NamedParameters)
        {
            newType.NamedParameters.Add(new NamedType(
                named.Name,
                SubstituteTypeParameters(named.Type, substitutions),
                named.IsRequired));
        }

        return newType;
    }

    private TypedefType SubstituteTypedefType(
        TypedefType type,
        IReadOnlyDictionary<TypeParameter, DartType> substitutions)
    {
        if (type.TypeArguments.Count == 0)
            return type;

        var newType = new TypedefType(type.Typedef, type.Nullability);
        foreach (var arg in type.TypeArguments)
        {
            newType.TypeArguments.Add(SubstituteTypeParameters(arg, substitutions));
        }
        return newType;
    }

    private RecordType SubstituteRecordType(
        RecordType type,
        IReadOnlyDictionary<TypeParameter, DartType> substitutions)
    {
        var newType = new RecordType(type.Nullability);
        
        foreach (var pos in type.Positional)
        {
            newType.Positional.Add(SubstituteTypeParameters(pos, substitutions));
        }
        
        foreach (var named in type.Named)
        {
            newType.Named.Add(new NamedType(
                named.Name,
                SubstituteTypeParameters(named.Type, substitutions),
                named.IsRequired));
        }

        return newType;
    }

    private static Nullability CombineNullability(Nullability a, Nullability b)
    {
        // If either is nullable, result is nullable
        if (a == Nullability.Nullable || b == Nullability.Nullable)
            return Nullability.Nullable;
        
        // If either is undetermined, result is undetermined
        if (a == Nullability.Undetermined || b == Nullability.Undetermined)
            return Nullability.Undetermined;
        
        // If either is legacy, result is legacy
        if (a == Nullability.Legacy || b == Nullability.Legacy)
            return Nullability.Legacy;
        
        return Nullability.NonNullable;
    }

    #endregion

    #region Type Argument Inference

    /// <summary>
    /// Infers type arguments for a generic method invocation.
    /// </summary>
    public IList<DartType> InferTypeArguments(
        FunctionType methodType,
        IList<DartType> argumentTypes,
        DartType? contextType)
    {
        var typeParams = methodType.TypeParameters;
        if (typeParams.Count == 0)
            return Array.Empty<DartType>();

        var inferred = new Dictionary<TypeParameter, DartType>();

        // Match argument types with parameter types
        var paramTypes = methodType.PositionalParameters;
        for (int i = 0; i < Math.Min(argumentTypes.Count, paramTypes.Count); i++)
        {
            InferFromMatch(paramTypes[i], argumentTypes[i], typeParams, inferred);
        }

        // Use context type for return type inference
        if (contextType != null)
        {
            InferFromMatch(methodType.ReturnType, contextType, typeParams, inferred);
        }

        // Build result list
        var result = new List<DartType>();
        foreach (var typeParam in typeParams)
        {
            if (inferred.TryGetValue(typeParam, out var inferredType))
            {
                result.Add(inferredType);
            }
            else
            {
                // Use bound or dynamic as fallback
                result.Add(typeParam.Bound ?? DartType.Dynamic);
            }
        }

        return result;
    }

    private void InferFromMatch(
        DartType parameterType,
        DartType argumentType,
        IList<TypeParameter> typeParams,
        Dictionary<TypeParameter, DartType> inferred)
    {
        if (parameterType is TypeParameterType tpt && typeParams.Contains(tpt.Parameter))
        {
            if (!inferred.ContainsKey(tpt.Parameter))
            {
                inferred[tpt.Parameter] = argumentType;
            }
            return;
        }

        if (parameterType is InterfaceType pit && argumentType is InterfaceType ait)
        {
            if (pit.Class == ait.Class)
            {
                for (int i = 0; i < Math.Min(pit.TypeArguments.Count, ait.TypeArguments.Count); i++)
                {
                    InferFromMatch(pit.TypeArguments[i], ait.TypeArguments[i], typeParams, inferred);
                }
            }
        }

        if (parameterType is FunctionType pft && argumentType is FunctionType aft)
        {
            InferFromMatch(pft.ReturnType, aft.ReturnType, typeParams, inferred);
            for (int i = 0; i < Math.Min(pft.PositionalParameters.Count, aft.PositionalParameters.Count); i++)
            {
                // Note: parameter types are contravariant
                InferFromMatch(pft.PositionalParameters[i], aft.PositionalParameters[i], typeParams, inferred);
            }
        }
    }

    #endregion

    #region Generic Type Utilities

    /// <summary>
    /// Checks if a type contains any unresolved type parameters.
    /// </summary>
    public bool HasUnresolvedTypeParameters(DartType type)
    {
        return type switch
        {
            TypeParameterType tpt => ResolveTypeParameter(tpt.Parameter) == null,
            InterfaceType it => it.TypeArguments.Any(HasUnresolvedTypeParameters),
            FunctionType ft => HasUnresolvedTypeParameters(ft.ReturnType) ||
                               ft.PositionalParameters.Any(HasUnresolvedTypeParameters) ||
                               ft.NamedParameters.Any(n => HasUnresolvedTypeParameters(n.Type)),
            TypedefType tdt => tdt.TypeArguments.Any(HasUnresolvedTypeParameters),
            RecordType rt => rt.Positional.Any(HasUnresolvedTypeParameters) ||
                             rt.Named.Any(n => HasUnresolvedTypeParameters(n.Type)),
            FutureOrType fot => HasUnresolvedTypeParameters(fot.TypeArgument),
            _ => false
        };
    }

    /// <summary>
    /// Gets all type parameters used in a type.
    /// </summary>
    public ISet<TypeParameter> GetUsedTypeParameters(DartType type)
    {
        var result = new HashSet<TypeParameter>();
        CollectTypeParameters(type, result);
        return result;
    }

    private void CollectTypeParameters(DartType type, HashSet<TypeParameter> result)
    {
        switch (type)
        {
            case TypeParameterType tpt:
                result.Add(tpt.Parameter);
                break;
            
            case InterfaceType it:
                foreach (var arg in it.TypeArguments)
                    CollectTypeParameters(arg, result);
                break;
            
            case FunctionType ft:
                CollectTypeParameters(ft.ReturnType, result);
                foreach (var param in ft.PositionalParameters)
                    CollectTypeParameters(param, result);
                foreach (var named in ft.NamedParameters)
                    CollectTypeParameters(named.Type, result);
                break;
            
            case TypedefType tdt:
                foreach (var arg in tdt.TypeArguments)
                    CollectTypeParameters(arg, result);
                break;
            
            case RecordType rt:
                foreach (var pos in rt.Positional)
                    CollectTypeParameters(pos, result);
                foreach (var named in rt.Named)
                    CollectTypeParameters(named.Type, result);
                break;
            
            case FutureOrType fot:
                CollectTypeParameters(fot.TypeArgument, result);
                break;
        }
    }

    #endregion
}
