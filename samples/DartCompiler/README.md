# DartCompiler Sample

This sample demonstrates how to compile and execute actual `.dart` source files using IronDart.

## Prerequisites

- **Dart SDK**: Must be installed and available in PATH
  - Install from: https://dart.dev/get-dart
  - Verify with: `dart --version`

## Included Dart Files

The sample includes several Dart source files demonstrating different language features:

### hello.dart
Simple "Hello World" example showing:
- Basic program structure
- Command line arguments
- List operations (map, reduce)

### calculator.dart
Object-oriented example showing:
- Class definition with constructor
- Getter properties
- Method chaining
- Exception handling
- Top-level functions

### person.dart
Advanced class example showing:
- Named parameters
- Named constructors
- Factory constructors
- Inheritance
- Null safety
- Method overrides

### async_demo.dart
Asynchronous programming example showing:
- async/await syntax
- Future operations
- Stream generation with async*
- Error handling in async code
- Completers

### collections.dart
Collection operations example showing:
- List operations (add, remove, map, where, reduce, fold)
- Map operations (access, iteration, transformation)
- Set operations (union, intersection, difference)
- Iterable methods (any, every, skip, take, expand)
- Collection literals with spread and if/for

## Running the Sample

```bash
# Run with interactive menu
dotnet run

# Run a specific file
dotnet run hello

# Run multiple files
dotnet run hello calculator person
```

## How It Works

1. **Dart SDK Detection**: The sample checks if the Dart SDK is available
2. **Source Discovery**: Locates `.dart` files in the `dart/` directory
3. **Compilation**: Uses `dart compile kernel` to compile to Kernel binary format
4. **Loading**: Loads the compiled `.dill` file into IronDart
5. **Execution**: Executes the `main()` function

## Architecture

```
[.dart source] → [Dart SDK CFE] → [.dill kernel] → [IronDart Kernel Reader] → [.NET IL] → [CLR Execution]
```

## Current Status

The sample demonstrates the complete compilation pipeline:

1. ✅ **Dart SDK Integration**: Successfully detects and uses the Dart SDK
2. ✅ **Source Compilation**: Uses `dart compile kernel` to create `.dill` files
3. ✅ **Kernel Header Parsing**: Reads magic number, format version, and SDK hash
4. ⚠️ **Library Parsing**: Work-in-progress (Kernel binary format is complex)
5. 🔜 **Code Generation**: Planned after library parsing is complete

The Dart Kernel binary format uses a component index at the end of the file to
locate libraries, classes, and procedures. Full AST parsing and .NET code
generation is under active development.

## Example Output

```
Dart Compiler Sample
====================

Dart SDK: Dart SDK version: 3.x.x

Found 5 Dart source files in: /path/to/dart
  - hello.dart
  - calculator.dart
  - person.dart
  - async_demo.dart
  - collections.dart

Select a Dart file to run (or 'all' to run all, 'quit' to exit):
  1. hello.dart
  2. calculator.dart
  ...
```
