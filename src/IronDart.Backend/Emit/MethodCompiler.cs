// Copyright (c) IronDart Contributors. All rights reserved.
// Licensed under the MIT License.

using System.Reflection.Emit;
using IronDart.Backend.TypeSystem;
using IronDart.Kernel;

namespace IronDart.Backend.Emit;

/// <summary>
/// Compiles a single Dart method/procedure to IL.
/// </summary>
public class MethodCompiler
{
    private readonly Dictionary<VariableDeclaration, LocalBuilder> _locals = new();
    private readonly Dictionary<VariableDeclaration, int> _parameters = new();
    private readonly Stack<(Label Continue, Label Break)> _loopStack = new();
    private readonly Dictionary<Statement, Label> _labels = new();
    
    public TypeMapper TypeMapper { get; }
    public ILGenerator IL { get; }
    public ExpressionEmitter ExpressionEmitter { get; }
    public StatementEmitter StatementEmitter { get; }
    
    /// <summary>
    /// Gets or sets whether the current method is async.
    /// </summary>
    public bool IsAsyncMethod { get; private set; }
    
    /// <summary>
    /// Gets or sets the async marker for the current method.
    /// </summary>
    public AsyncMarker AsyncMarker { get; private set; }
    
    public MethodCompiler(TypeMapper typeMapper, ILGenerator il)
    {
        TypeMapper = typeMapper;
        IL = il;
        ExpressionEmitter = new ExpressionEmitter(this);
        StatementEmitter = new StatementEmitter(this);
    }

    /// <summary>
    /// Compiles a procedure body.
    /// </summary>
    public void CompileProcedure(Procedure procedure)
    {
        // Map parameters
        var function = procedure.Function;
        if (function != null)
        {
            // Set async marker
            AsyncMarker = function.AsyncMarker;
            IsAsyncMethod = AsyncMarker == AsyncMarker.Async || AsyncMarker == AsyncMarker.AsyncStar;
            
            int paramIndex = procedure.IsStatic ? 0 : 1; // Skip 'this' for instance methods
            
            foreach (var param in function.PositionalParameters)
            {
                _parameters[param] = paramIndex++;
            }
            
            foreach (var param in function.NamedParameters)
            {
                _parameters[param] = paramIndex++;
            }
            
            // Compile body
            if (function.Body != null)
            {
                StatementEmitter.Visit(function.Body, IL);
            }
            
            // Ensure method returns
            if (function.ReturnType is VoidType)
            {
                IL.Emit(OpCodes.Ret);
            }
        }
    }

    /// <summary>
    /// Compiles a constructor body.
    /// </summary>
    public void CompileConstructor(Constructor constructor)
    {
        var function = constructor.Function;
        if (function != null)
        {
            int paramIndex = 1; // Skip 'this'
            
            foreach (var param in function.PositionalParameters)
            {
                _parameters[param] = paramIndex++;
            }
            
            foreach (var param in function.NamedParameters)
            {
                _parameters[param] = paramIndex++;
            }
            
            // Emit field initializers
            foreach (var initializer in constructor.Initializers)
            {
                CompileInitializer(initializer);
            }
            
            // Compile body
            if (function.Body != null)
            {
                StatementEmitter.Visit(function.Body, IL);
            }
        }
        
        IL.Emit(OpCodes.Ret);
    }

    private void CompileInitializer(Initializer initializer)
    {
        switch (initializer)
        {
            case FieldInitializer fieldInit:
                // this.field = value
                IL.Emit(OpCodes.Ldarg_0); // this
                ExpressionEmitter.Visit(fieldInit.Value!, IL);
                // Would need to emit Stfld with actual field info
                IL.Emit(OpCodes.Pop);
                IL.Emit(OpCodes.Pop);
                break;
                
            case SuperInitializer superInit:
                // super(args)
                IL.Emit(OpCodes.Ldarg_0); // this
                foreach (var arg in superInit.Arguments?.Positional ?? Enumerable.Empty<Expression>())
                {
                    ExpressionEmitter.Visit(arg, IL);
                }
                // Would need to emit Call to base constructor
                var argCount = (superInit.Arguments?.Positional?.Count ?? 0) + 1;
                for (int i = 0; i < argCount; i++)
                    IL.Emit(OpCodes.Pop);
                break;
                
            case RedirectingInitializer redirectInit:
                // this(args)
                IL.Emit(OpCodes.Ldarg_0); // this
                foreach (var arg in redirectInit.Arguments?.Positional ?? Enumerable.Empty<Expression>())
                {
                    ExpressionEmitter.Visit(arg, IL);
                }
                // Would need to emit Call to other constructor
                var rArgCount = (redirectInit.Arguments?.Positional?.Count ?? 0) + 1;
                for (int i = 0; i < rArgCount; i++)
                    IL.Emit(OpCodes.Pop);
                break;
                
            case LocalInitializer localInit:
                // Local variable in initializer list
                if (localInit.Variable != null)
                {
                    var local = DeclareLocal(localInit.Variable);
                    if (localInit.Variable.Initializer != null)
                    {
                        ExpressionEmitter.Visit(localInit.Variable.Initializer, IL);
                        IL.Emit(OpCodes.Stloc, local);
                    }
                }
                break;
        }
    }

    /// <summary>
    /// Declares a local variable.
    /// </summary>
    public LocalBuilder DeclareLocal(VariableDeclaration variable)
    {
        if (_locals.TryGetValue(variable, out var existing))
            return existing;
            
        var type = variable.Type != null 
            ? TypeMapper.MapType(variable.Type) 
            : typeof(object);
        var local = IL.DeclareLocal(type);
        _locals[variable] = local;
        return local;
    }

    /// <summary>
    /// Tries to get a local variable.
    /// </summary>
    public bool TryGetLocal(VariableDeclaration variable, out LocalBuilder local)
    {
        return _locals.TryGetValue(variable, out local!);
    }

    /// <summary>
    /// Tries to get a parameter index.
    /// </summary>
    public bool TryGetParameter(VariableDeclaration variable, out int index)
    {
        return _parameters.TryGetValue(variable, out index);
    }

    /// <summary>
    /// Pushes loop labels onto the stack.
    /// </summary>
    public void PushLoop(Label continueLabel, Label breakLabel)
    {
        _loopStack.Push((continueLabel, breakLabel));
    }

    /// <summary>
    /// Pops loop labels from the stack.
    /// </summary>
    public void PopLoop()
    {
        _loopStack.Pop();
    }

    /// <summary>
    /// Tries to get the current break label.
    /// </summary>
    public bool TryGetBreakLabel(out Label label)
    {
        if (_loopStack.Count > 0)
        {
            label = _loopStack.Peek().Break;
            return true;
        }
        label = default;
        return false;
    }

    /// <summary>
    /// Tries to get the current continue label.
    /// </summary>
    public bool TryGetContinueLabel(out Label label)
    {
        if (_loopStack.Count > 0)
        {
            label = _loopStack.Peek().Continue;
            return true;
        }
        label = default;
        return false;
    }

    /// <summary>
    /// Gets or creates a label for a statement.
    /// </summary>
    public Label GetOrCreateLabel(Statement statement)
    {
        if (!_labels.TryGetValue(statement, out var label))
        {
            label = IL.DefineLabel();
            _labels[statement] = label;
        }
        return label;
    }
}
