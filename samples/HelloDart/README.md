# Hello Dart Sample

This sample demonstrates basic IronDart hosting capabilities - running Dart code from .NET.

## Running the Sample

```bash
dotnet run
```

## Features Demonstrated

### 1. Expression Evaluation

```csharp
var result = engine.Evaluate("2 + 2");
// result = 4
```

### 2. Variable Sharing

```csharp
scope.SetVariable("name", "World");
var greeting = engine.Evaluate("'Hello, $name!'", scope);
// greeting = "Hello, World!"
```

### 3. Function Execution

```csharp
engine.Execute(@"
    int factorial(int n) {
        if (n <= 1) return 1;
        return n * factorial(n - 1);
    }
", scope);

var result = engine.Evaluate("factorial(5)", scope);
// result = 120
```

### 4. Class Definition

```csharp
engine.Execute(@"
    class Person {
        final String name;
        Person(this.name);
        String greet() => 'Hello, I am $name';
    }
", scope);

engine.Execute("var person = Person('Alice');", scope);
var greeting = engine.Evaluate("person.greet()", scope);
// greeting = "Hello, I am Alice"
```

### 5. Collection Operations

```csharp
var sum = engine.Evaluate("[1, 2, 3, 4, 5].reduce((a, b) => a + b)");
// sum = 15

var evens = engine.Evaluate("[1, 2, 3, 4, 5, 6].where((x) => x % 2 == 0).toList()");
// evens = [2, 4, 6]
```

### 6. Async/Await

```csharp
engine.Execute(@"
    Future<String> fetchData() async {
        await Future.delayed(Duration(seconds: 1));
        return 'Data loaded!';
    }
", scope);

var result = await engine.EvaluateAsync("fetchData()", scope);
// result = "Data loaded!"
```

## API Overview

### DartEngine

The main entry point for executing Dart code.

```csharp
using var engine = new DartEngine();

// Execute statements (no return value)
engine.Execute("print('Hello');");

// Evaluate expressions (returns a value)
var result = engine.Evaluate("1 + 1");

// Async evaluation
var asyncResult = await engine.EvaluateAsync("Future.value(42)");
```

### DartScope

A container for variables shared between .NET and Dart.

```csharp
using var scope = engine.CreateScope();

// Set variables
scope.SetVariable("x", 10);
scope.SetVariable("name", "Dart");
scope.SetVariable("items", new[] { 1, 2, 3 });

// Get variables
var value = scope.GetVariable<int>("x");

// Variables are accessible in Dart code
engine.Evaluate("x * 2", scope); // Returns 20
```

## Type Mapping

| Dart Type | .NET Type |
|-----------|-----------|
| int | int, long |
| double | double |
| bool | bool |
| String | string |
| List | List<T>, array |
| Map | Dictionary<K,V> |
| null | null |
| Future<T> | Task<T> |

## Error Handling

```csharp
try
{
    engine.Execute("throw Exception('Oops!');");
}
catch (DartException ex)
{
    Console.WriteLine($"Dart error: {ex.Message}");
}
```
