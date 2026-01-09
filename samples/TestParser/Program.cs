using System;
using System.Diagnostics;
using System.IO;
using IronDart.Kernel;

class Program
{
    static void Main(string[] args)
    {
        // Add trace listener to console
        Trace.Listeners.Add(new ConsoleTraceListener());
        
        if (args.Length == 0)
        {
            Console.WriteLine("Usage: TestParser <path-to-dill-file>");
            return;
        }

        var dillPath = args[0];
        if (!File.Exists(dillPath))
        {
            Console.WriteLine($"File not found: {dillPath}");
            return;
        }

        Console.WriteLine($"Parsing: {dillPath}");
        Console.WriteLine($"File size: {new FileInfo(dillPath).Length} bytes");
        Console.WriteLine();

        try
        {
            var reader = new KernelReader();
            using var stream = File.OpenRead(dillPath);
            var component = reader.ReadComponent(stream);

            Console.WriteLine($"=== Component Summary ===");
            Console.WriteLine($"Libraries count: {component.Libraries.Count}");
            Console.WriteLine();

            foreach (var lib in component.Libraries)
            {
                Console.WriteLine($"Library: {lib.ImportUri}");
                Console.WriteLine($"  FileUri: {lib.FileUri}");
                Console.WriteLine($"  Classes: {lib.Classes.Count}");
                Console.WriteLine($"  Procedures: {lib.Procedures.Count}");
                Console.WriteLine($"  Fields: {lib.Fields.Count}");
                Console.WriteLine($"  Typedefs: {lib.Typedefs.Count}");

                foreach (var proc in lib.Procedures)
                {
                    Console.WriteLine($"    Procedure: {proc.Name ?? "(null name)"}");
                    Console.WriteLine($"      Kind: {proc.Kind}");
                    Console.WriteLine($"      HasBody: {proc.Function != null}");
                    if (proc.Function != null)
                    {
                        Console.WriteLine($"      Body type: {proc.Function.Body?.GetType().Name ?? "null"}");
                        
                        // Print details of main body
                        if (proc.Name == "main" && proc.Function.Body != null)
                        {
                            PrintStatement(proc.Function.Body, "        ");
                        }
                    }
                }

                foreach (var cls in lib.Classes)
                {
                    Console.WriteLine($"    Class: {cls.Name}");
                    Console.WriteLine($"      Procedures: {cls.Procedures.Count}");
                    Console.WriteLine($"      Fields: {cls.Fields.Count}");
                    Console.WriteLine($"      Constructors: {cls.Constructors.Count}");
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error: {ex.GetType().Name}: {ex.Message}");
            Console.WriteLine(ex.StackTrace);
        }
    }
    
    static void PrintStatement(Statement stmt, string indent)
    {
        Console.WriteLine($"{indent}Statement: {stmt.GetType().Name}");
        
        switch (stmt)
        {
            case Block block:
                Console.WriteLine($"{indent}  Statements count: {block.Statements.Count}");
                foreach (var s in block.Statements)
                {
                    PrintStatement(s, indent + "    ");
                }
                break;
                
            case ExpressionStatement exprStmt:
                Console.WriteLine($"{indent}  Expression: {exprStmt.Expression?.GetType().Name ?? "null"}");
                if (exprStmt.Expression != null)
                {
                    PrintExpression(exprStmt.Expression, indent + "    ");
                }
                break;
                
            case ReturnStatement retStmt:
                Console.WriteLine($"{indent}  Expression: {retStmt.Expression?.GetType().Name ?? "void"}");
                if (retStmt.Expression != null)
                {
                    PrintExpression(retStmt.Expression, indent + "    ");
                }
                break;
                
            case VariableDeclaration varDecl:
                Console.WriteLine($"{indent}  Name: {varDecl.Name}");
                Console.WriteLine($"{indent}  Type: {varDecl.Type?.GetType().Name ?? "inferred"}");
                if (varDecl.Initializer != null)
                {
                    Console.WriteLine($"{indent}  Initializer:");
                    PrintExpression(varDecl.Initializer, indent + "    ");
                }
                break;
        }
    }
    
    static void PrintExpression(Expression expr, string indent)
    {
        Console.WriteLine($"{indent}Expression: {expr.GetType().Name}");
        
        switch (expr)
        {
            case StaticInvocation staticInv:
                Console.WriteLine($"{indent}  Target: {staticInv.Target?.GetType().Name ?? "null"}");
                if (staticInv.Target is Procedure proc)
                {
                    Console.WriteLine($"{indent}    Procedure name: {proc.Name}");
                    Console.WriteLine($"{indent}    EnclosingLibrary: {proc.EnclosingLibrary?.Name}");
                }
                Console.WriteLine($"{indent}  Arguments count: {staticInv.Arguments?.Positional?.Count ?? 0}");
                if (staticInv.Arguments?.Positional != null)
                {
                    foreach (var arg in staticInv.Arguments.Positional)
                    {
                        PrintExpression(arg, indent + "    ");
                    }
                }
                break;
                
            case StringLiteral strLit:
                Console.WriteLine($"{indent}  Value: \"{strLit.Value}\"");
                break;
                
            case IntLiteral intLit:
                Console.WriteLine($"{indent}  Value: {intLit.Value}");
                break;
                
            case MethodInvocation methodInv:
                Console.WriteLine($"{indent}  Name: {methodInv.Name}");
                Console.WriteLine($"{indent}  Receiver: {methodInv.Receiver?.GetType().Name ?? "null"}");
                if (methodInv.Receiver != null)
                {
                    PrintExpression(methodInv.Receiver, indent + "    ");
                }
                break;
                
            case VariableGet varGet:
                Console.WriteLine($"{indent}  Variable: {varGet.Variable?.Name ?? "null"}");
                break;
                
            case ConstantExpression constExpr:
                Console.WriteLine($"{indent}  Constant: {constExpr.Constant?.GetType().Name ?? "null"}");
                if (constExpr.Constant is StringConstant strConst)
                {
                    Console.WriteLine($"{indent}    Value: \"{strConst.Value}\"");
                }
                break;
        }
    }
}
