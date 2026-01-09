using IronDart.Hosting;

namespace HelloDartSample;

/// <summary>
/// Simple sample demonstrating basic IronDart hosting capabilities.
/// </summary>
public class Program
{
    public static void Main(string[] args)
    {
        Console.WriteLine("Hello Dart Sample");
        Console.WriteLine("=================");
        Console.WriteLine();

        // Create the Dart engine with output configuration
        using var engine = new DartEngine(new DartEngineOptions
        {
            Output = Console.Out,
            ErrorOutput = Console.Error
        });

        // Create a scope for variable sharing
        var scope = engine.CreateScope();

        Console.WriteLine("1. Variable Sharing with Scope");
        Console.WriteLine("------------------------------");

        // Set variables from .NET
        scope.SetVariable("name", "IronDart");
        scope.SetVariable("version", 1.0);
        scope.SetVariable("greeting", "Hello from .NET!");

        // Read them back
        Console.WriteLine($"   name = {scope.GetVariable("name")}");
        Console.WriteLine($"   version = {scope.GetVariable<double>("version")}");
        Console.WriteLine($"   greeting = {scope.GetVariable("greeting")}");

        Console.WriteLine();
        Console.WriteLine("2. Working with Pre-compiled Kernel (.dill)");
        Console.WriteLine("-------------------------------------------");

        Console.WriteLine(@"   To use this sample with real Dart code, first compile your Dart file:
   
   $ dart compile kernel myapp.dart -o myapp.dill
   
   Then load and execute:
   
   var assembly = engine.CompileFromKernel(""myapp.dill"");
   engine.ExecuteMain(assembly, args);
");

        Console.WriteLine("3. Compile Dart Source (requires Dart SDK)");
        Console.WriteLine("------------------------------------------");

        var dartCode = @"
void main(List<String> args) {
  print('Hello from Dart!');
  print('Arguments: $args');
  
  var numbers = [1, 2, 3, 4, 5];
  var doubled = numbers.map((n) => n * 2).toList();
  print('Doubled: $doubled');
}
";
        Console.WriteLine($"   Dart source code:");
        Console.WriteLine("   " + dartCode.Replace("\n", "\n   "));

        try
        {
            // This requires the Dart SDK to be installed
            var assembly = engine.CompileSource(dartCode);
            Console.WriteLine("   Compilation successful!");
            
            // Execute with arguments
            Console.WriteLine("\n   Executing main():");
            engine.ExecuteMain(assembly, ["arg1", "arg2"]);
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("Dart SDK"))
        {
            Console.WriteLine($"\n   Note: {ex.Message}");
            Console.WriteLine("   Install Dart SDK from https://dart.dev/get-dart to compile source code.");
        }
        catch (DartCompilationException ex)
        {
            Console.WriteLine($"\n   Compilation error: {ex.Message}");
        }
        catch (System.IO.InvalidDataException ex)
        {
            Console.WriteLine($"\n   Kernel reading error: {ex.Message}");
            Console.WriteLine("   (Kernel reader is still in development)");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"\n   Error: {ex.GetType().Name}: {ex.Message}");
        }

        Console.WriteLine();
        Console.WriteLine("4. Type and Function Access");
        Console.WriteLine("---------------------------");

        Console.WriteLine(@"   After compiling Dart code, you can access types and functions:
   
   // Get a type
   var type = engine.GetType(assembly, ""MyClass"");
   
   // Create an instance  
   var instance = engine.CreateInstance(assembly, ""MyClass"", arg1, arg2);
   
   // Invoke a top-level function
   var result = engine.InvokeFunction(assembly, ""myFunction"", arg1);
");

        Console.WriteLine("5. Dynamic Variable Access");
        Console.WriteLine("--------------------------");

        // DartScope inherits from DynamicObject for dynamic member access
        dynamic dynamicScope = scope;
        dynamicScope.dynamicValue = 42;
        dynamicScope.message = "Set dynamically!";

        Console.WriteLine($"   dynamicValue = {scope.GetVariable("dynamicValue")}");
        Console.WriteLine($"   message = {scope.GetVariable("message")}");

        Console.WriteLine();
        Console.WriteLine("6. Error Handling");
        Console.WriteLine("-----------------");

        try
        {
            // This will throw because no code has been executed in the scope
            scope.InvokeFunction("nonExistentFunction");
        }
        catch (InvalidOperationException ex)
        {
            Console.WriteLine($"   Expected error: {ex.Message}");
        }

        Console.WriteLine();
        Console.WriteLine("Sample completed successfully!");
    }
}
