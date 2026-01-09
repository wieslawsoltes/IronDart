// Copyright (c) IronDart Contributors. All rights reserved.
// Licensed under the MIT License.

using System.Reflection;
using System.Reflection.Emit;
using IronDart.Backend.TypeSystem;
using IronDart.Kernel;

namespace IronDart.Backend.Emit;

/// <summary>
/// Compiles Dart closures/lambdas to .NET delegates.
/// </summary>
/// <remarks>
/// Dart closures can capture local variables from enclosing scopes.
/// This requires creating a closure class that holds the captured variables.
/// 
/// Strategy:
/// 1. Non-capturing lambdas: compile to a static method and create delegate directly
/// 2. Capturing closures: create a closure class with fields for captured vars,
///    compile body as instance method, create delegate bound to closure instance
/// </remarks>
public class ClosureCompiler
{
    private readonly TypeMapper _typeMapper;
    private readonly ModuleBuilder _moduleBuilder;
    private int _closureCounter;
    
    public ClosureCompiler(TypeMapper typeMapper, ModuleBuilder moduleBuilder)
    {
        _typeMapper = typeMapper;
        _moduleBuilder = moduleBuilder;
    }

    /// <summary>
    /// Analyzes a function expression to determine what variables it captures.
    /// </summary>
    public CapturedVariables AnalyzeCapturedVariables(FunctionExpression funcExpr)
    {
        var result = new CapturedVariables();
        
        if (funcExpr.Function?.Body == null)
            return result;
        
        var visitor = new CaptureAnalyzer(result, funcExpr.Function);
        visitor.VisitStatement(funcExpr.Function.Body);
        
        return result;
    }

    /// <summary>
    /// Creates a closure class type for a function expression.
    /// </summary>
    public TypeBuilder CreateClosureClass(FunctionExpression funcExpr, CapturedVariables captured, string? nameHint = null)
    {
        var name = $"<>c__DisplayClass{_closureCounter++}_{nameHint ?? "lambda"}";
        
        var typeBuilder = _moduleBuilder.DefineType(
            name,
            TypeAttributes.NotPublic | TypeAttributes.Sealed | TypeAttributes.Class,
            typeof(object)
        );
        
        // Add fields for each captured variable
        foreach (var variable in captured.Variables)
        {
            var fieldType = variable.Type != null 
                ? _typeMapper.MapType(variable.Type) 
                : typeof(object);
            
            typeBuilder.DefineField(
                GetFieldName(variable),
                fieldType,
                FieldAttributes.Public
            );
        }
        
        // Add default constructor
        var ctor = typeBuilder.DefineDefaultConstructor(MethodAttributes.Public);
        
        return typeBuilder;
    }

    /// <summary>
    /// Compiles the lambda body as an instance method on the closure class.
    /// </summary>
    public MethodBuilder CompileLambdaMethod(
        TypeBuilder closureType,
        FunctionExpression funcExpr,
        CapturedVariables captured)
    {
        var function = funcExpr.Function!;
        
        var returnType = function.ReturnType != null
            ? _typeMapper.MapType(function.ReturnType)
            : typeof(object);
        
        var paramTypes = function.PositionalParameters
            .Select(p => p.Type != null ? _typeMapper.MapType(p.Type) : typeof(object))
            .ToArray();
        
        var methodBuilder = closureType.DefineMethod(
            "Invoke",
            MethodAttributes.Public | MethodAttributes.HideBySig,
            returnType,
            paramTypes
        );
        
        // Note: Actually compiling the method body requires integrating with MethodCompiler
        // This would need the closure fields to be accessible for captured variable reads/writes
        // For now, just create an empty method that returns default
        var il = methodBuilder.GetILGenerator();
        
        if (returnType == typeof(void))
        {
            il.Emit(OpCodes.Ret);
        }
        else if (returnType.IsValueType)
        {
            var local = il.DeclareLocal(returnType);
            il.Emit(OpCodes.Ldloca, local);
            il.Emit(OpCodes.Initobj, returnType);
            il.Emit(OpCodes.Ldloc, local);
            il.Emit(OpCodes.Ret);
        }
        else
        {
            il.Emit(OpCodes.Ldnull);
            il.Emit(OpCodes.Ret);
        }
        
        return methodBuilder;
    }

    /// <summary>
    /// Gets the delegate type that matches the function signature.
    /// </summary>
    public Type GetDelegateType(FunctionNode function)
    {
        var returnType = function.ReturnType != null
            ? _typeMapper.MapType(function.ReturnType)
            : typeof(object);
        
        var paramTypes = function.PositionalParameters
            .Select(p => p.Type != null ? _typeMapper.MapType(p.Type) : typeof(object))
            .ToList();
        
        if (returnType == typeof(void))
        {
            return GetActionType(paramTypes);
        }
        else
        {
            return GetFuncType(paramTypes, returnType);
        }
    }

    private static Type GetActionType(List<Type> paramTypes)
    {
        return paramTypes.Count switch
        {
            0 => typeof(Action),
            1 => typeof(Action<>).MakeGenericType(paramTypes.ToArray()),
            2 => typeof(Action<,>).MakeGenericType(paramTypes.ToArray()),
            3 => typeof(Action<,,>).MakeGenericType(paramTypes.ToArray()),
            4 => typeof(Action<,,,>).MakeGenericType(paramTypes.ToArray()),
            5 => typeof(Action<,,,,>).MakeGenericType(paramTypes.ToArray()),
            6 => typeof(Action<,,,,,>).MakeGenericType(paramTypes.ToArray()),
            7 => typeof(Action<,,,,,,>).MakeGenericType(paramTypes.ToArray()),
            8 => typeof(Action<,,,,,,,>).MakeGenericType(paramTypes.ToArray()),
            _ => typeof(Action) // Fallback for more params
        };
    }

    private static Type GetFuncType(List<Type> paramTypes, Type returnType)
    {
        var allTypes = paramTypes.Concat(new[] { returnType }).ToArray();
        
        return paramTypes.Count switch
        {
            0 => typeof(Func<>).MakeGenericType(returnType),
            1 => typeof(Func<,>).MakeGenericType(allTypes),
            2 => typeof(Func<,,>).MakeGenericType(allTypes),
            3 => typeof(Func<,,,>).MakeGenericType(allTypes),
            4 => typeof(Func<,,,,>).MakeGenericType(allTypes),
            5 => typeof(Func<,,,,,>).MakeGenericType(allTypes),
            6 => typeof(Func<,,,,,,>).MakeGenericType(allTypes),
            7 => typeof(Func<,,,,,,,>).MakeGenericType(allTypes),
            8 => typeof(Func<,,,,,,,,>).MakeGenericType(allTypes),
            _ => typeof(Func<object>) // Fallback for more params
        };
    }

    private static string GetFieldName(VariableDeclaration variable)
    {
        return variable.Name ?? $"_var{variable.GetHashCode():X}";
    }
}

/// <summary>
/// Holds information about variables captured by a closure.
/// </summary>
public class CapturedVariables
{
    public List<VariableDeclaration> Variables { get; } = new();
    public bool CapturesThis { get; set; }
    public bool HasCaptures => Variables.Count > 0 || CapturesThis;
}

/// <summary>
/// Visitor that analyzes what variables a closure captures.
/// </summary>
internal class CaptureAnalyzer
{
    private readonly CapturedVariables _result;
    private readonly FunctionNode _function;
    private readonly HashSet<VariableDeclaration> _localDefs = new();
    
    public CaptureAnalyzer(CapturedVariables result, FunctionNode function)
    {
        _result = result;
        _function = function;
        
        // Parameters are local definitions
        foreach (var param in function.PositionalParameters)
            _localDefs.Add(param);
        foreach (var param in function.NamedParameters)
            _localDefs.Add(param);
    }

    public void VisitStatement(Statement stmt)
    {
        switch (stmt)
        {
            case Block block:
                foreach (var s in block.Statements)
                    VisitStatement(s);
                break;
                
            case VariableDeclaration varDecl:
                _localDefs.Add(varDecl);
                if (varDecl.Initializer != null)
                    VisitExpression(varDecl.Initializer);
                break;
                
            case ExpressionStatement exprStmt:
                if (exprStmt.Expression != null)
                    VisitExpression(exprStmt.Expression);
                break;
                
            case ReturnStatement ret:
                if (ret.Expression != null)
                    VisitExpression(ret.Expression);
                break;
                
            case IfStatement ifStmt:
                VisitExpression(ifStmt.Condition!);
                VisitStatement(ifStmt.Then!);
                if (ifStmt.Otherwise != null)
                    VisitStatement(ifStmt.Otherwise);
                break;
                
            case WhileStatement whileStmt:
                VisitExpression(whileStmt.Condition!);
                VisitStatement(whileStmt.Body!);
                break;
                
            case DoStatement doStmt:
                VisitStatement(doStmt.Body!);
                VisitExpression(doStmt.Condition!);
                break;
                
            case ForStatement forStmt:
                foreach (var v in forStmt.Variables)
                {
                    _localDefs.Add(v);
                    if (v.Initializer != null)
                        VisitExpression(v.Initializer);
                }
                if (forStmt.Condition != null)
                    VisitExpression(forStmt.Condition);
                foreach (var u in forStmt.Updates)
                    VisitExpression(u);
                VisitStatement(forStmt.Body!);
                break;
                
            case ForInStatement forInStmt:
                if (forInStmt.Variable != null)
                    _localDefs.Add(forInStmt.Variable);
                VisitExpression(forInStmt.Iterable!);
                VisitStatement(forInStmt.Body!);
                break;
                
            case TryCatch tryCatch:
                VisitStatement(tryCatch.Body!);
                foreach (var c in tryCatch.Catches)
                {
                    if (c.Exception != null)
                        _localDefs.Add(c.Exception);
                    if (c.StackTrace != null)
                        _localDefs.Add(c.StackTrace);
                    VisitStatement(c.Body!);
                }
                break;
                
            case TryFinally tryFinally:
                VisitStatement(tryFinally.Body!);
                VisitStatement(tryFinally.Finalizer!);
                break;
        }
    }

    public void VisitExpression(Expression expr)
    {
        switch (expr)
        {
            case VariableGet varGet:
                if (varGet.Variable != null && !_localDefs.Contains(varGet.Variable))
                {
                    // This is a captured variable from outer scope
                    if (!_result.Variables.Contains(varGet.Variable))
                        _result.Variables.Add(varGet.Variable);
                }
                break;
                
            case VariableSet varSet:
                if (varSet.Variable != null && !_localDefs.Contains(varSet.Variable))
                {
                    if (!_result.Variables.Contains(varSet.Variable))
                        _result.Variables.Add(varSet.Variable);
                }
                if (varSet.Value != null)
                    VisitExpression(varSet.Value);
                break;
                
            case ThisExpression:
                _result.CapturesThis = true;
                break;
                
            case FunctionExpression funcExpr:
                // Nested function - recursively analyze
                if (funcExpr.Function?.Body != null)
                {
                    var nested = new CaptureAnalyzer(_result, funcExpr.Function);
                    // Inherit our local definitions
                    foreach (var d in _localDefs)
                        nested._localDefs.Add(d);
                    nested.VisitStatement(funcExpr.Function.Body);
                }
                break;
                
            case InstanceInvocation inv:
                VisitExpression(inv.Receiver!);
                foreach (var arg in inv.Arguments?.Positional ?? Enumerable.Empty<Expression>())
                    VisitExpression(arg);
                break;
                
            case StaticInvocation staticInv:
                foreach (var arg in staticInv.Arguments?.Positional ?? Enumerable.Empty<Expression>())
                    VisitExpression(arg);
                break;
                
            case ConstructorInvocation ctorInv:
                foreach (var arg in ctorInv.Arguments?.Positional ?? Enumerable.Empty<Expression>())
                    VisitExpression(arg);
                break;
                
            case InstanceGet instGet:
                VisitExpression(instGet.Receiver!);
                break;
                
            case InstanceSet instSet:
                VisitExpression(instSet.Receiver!);
                VisitExpression(instSet.Value!);
                break;
                
            case ConditionalExpression cond:
                VisitExpression(cond.Condition!);
                VisitExpression(cond.Then!);
                VisitExpression(cond.Otherwise!);
                break;
                
            case LogicalExpression logical:
                VisitExpression(logical.Left!);
                VisitExpression(logical.Right!);
                break;
                
            case Not not:
                VisitExpression(not.Operand!);
                break;
                
            case Let let:
                if (let.Variable != null)
                {
                    _localDefs.Add(let.Variable);
                    if (let.Variable.Initializer != null)
                        VisitExpression(let.Variable.Initializer);
                }
                VisitExpression(let.Body!);
                break;
                
            case ListLiteral list:
                foreach (var e in list.Expressions)
                    VisitExpression(e);
                break;
                
            case MapLiteral map:
                foreach (var entry in map.Entries)
                {
                    VisitExpression(entry.Key!);
                    VisitExpression(entry.Value!);
                }
                break;
        }
    }
}
