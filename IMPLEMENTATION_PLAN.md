# IronDart Implementation Plan

## Overview

This document outlines the detailed implementation plan for IronDart, a .NET implementation of the Dart programming language and Flutter framework.

**Key Strategy**: Rather than building a complete Dart compiler from scratch, IronDart reuses the Dart SDK's **Common Front-End (CFE)** and **Kernel IR**. This is the same approach used by dart2js and dart2wasm. IronDart becomes a new backend that compiles Kernel AST to .NET IL.

### Why Not Just Embed the Dart VM?

The Dart VM is ~200K lines of C++ that implements everything. We considered three approaches:

| Approach | Description | Verdict |
|----------|-------------|---------|
| **Embed Dart VM** | P/Invoke to libdart native library | ❌ No .NET interop possible - two separate heaps/GCs |
| **Port Dart VM to C#** | Rewrite 200K lines of C++ | ❌ Impractical - years of work |
| **Kernel → .NET IL** | Compile Dart to .NET bytecode | ✅ **Our approach** - true .NET citizen |

The goal of IronDart is **interoperability** - Dart and .NET calling each other seamlessly. This is only possible if Dart compiles to .NET IL and runs on the CLR.

**Benefits of Kernel → .NET IL:**
- Eliminates months of lexer/parser development
- Guarantees 100% language compatibility
- Dart objects ARE .NET objects (can be passed to/from C#)
- Single garbage collector (CLR GC)
- Access to entire .NET ecosystem (NuGet, ASP.NET, Entity Framework, etc.)
- Automatically inherits new Dart language features

**Repository Structure**: Single mono-repo with Dart SDK and Flutter as Git submodules.

**Estimated Total Duration**: 24-30 months  
**Team Size**: 5-10 developers (core team)  
**Target Dart Version**: 3.x (tracking latest stable)

---

## Implementation Philosophy: Run Dart Code First

**CRITICAL PRINCIPLE**: Before implementing ANY Dart SDK library in C#, we MUST first attempt to run the actual Dart source code through IronDart.

### Decision Tree for Each dart:* Library

```
┌─────────────────────────────────────────────────────────────────────────────┐
│                    For each Dart SDK library (dart:*)                        │
├─────────────────────────────────────────────────────────────────────────────┤
│                                                                             │
│  Step 1: Compile original Dart code through IronDart                        │
│  ┌─────────────────────────────────────────────────────────────────────┐   │
│  │  Try: irondart compile sdk/lib/core/core.dart                        │   │
│  │  Result: Kernel → .NET IL                                            │   │
│  └─────────────────────────────────────────────────────────────────────┘   │
│                                    │                                        │
│                          ┌─────────┴─────────┐                              │
│                          ▼                   ▼                              │
│                     ✅ Works            ❌ Fails                            │
│                          │                   │                              │
│                          ▼                   ▼                              │
│             ┌─────────────────────┐ ┌─────────────────────┐                 │
│             │ USE COMPILED DART!  │ │ WHY does it fail?   │                 │
│             │ No C# needed.       │ │                     │                 │
│             └─────────────────────┘ └──────────┬──────────┘                 │
│                                                │                            │
│                          ┌─────────────────────┼─────────────────────┐      │
│                          ▼                     ▼                     ▼      │
│                    Native I/O             VM internal           External    │
│                    (dart:io)              (dart:_internal)      C library   │
│                          │                     │                     │      │
│                          ▼                     ▼                     ▼      │
│             ┌─────────────────────┐ ┌─────────────────────┐ ┌─────────────┐ │
│             │ Implement only the  │ │ Provide .NET        │ │ Use P/Invoke│ │
│             │ native binding      │ │ equivalent          │ │ or managed  │ │
│             │ layer in C#         │ │ primitives          │ │ alternative │ │
│             └─────────────────────┘ └─────────────────────┘ └─────────────┘ │
│                                                                             │
└─────────────────────────────────────────────────────────────────────────────┘
```

### Library Classification

**EVERYTHING is Dart code that compiles through IronDart.** 

The only C# we write is:
1. **Kernel reader** - parse .dill binary format
2. **IL backend** - emit .NET IL from Kernel AST
3. **OS/Hardware bridges** - only where Dart calls into native code that doesn't exist

| Library | Implementation | C# Needed? |
|---------|---------------|------------|
| dart:core | **Dart code → compiles** | Primitives map to CLR types |
| dart:async | **Dart code → compiles** | Timer needs OS bridge |
| dart:collection | **Dart code → compiles** | None |
| dart:convert | **Dart code → compiles** | None |
| dart:math | **Dart code → compiles** | Random needs OS bridge |
| dart:typed_data | **Dart code → compiles** | Maps to System.Memory |
| dart:io | **Dart code → compiles** | OS bridges (File, Socket, Process) |
| dart:isolate | **Dart code → compiles** | Thread primitives |
| dart:ui | **Dart code → compiles** | Skia calls (via SkiaSharp) |
| dart:ffi | **Dart code → compiles** | Maps to P/Invoke |
| dart:clr | **C# (new library)** | .NET interop |

**What are "native bridges"?**

Dart SDK libraries have `external` functions that call into the VM's C++ runtime.
We need to provide .NET implementations for those specific external functions.

```dart
// In dart:io (Dart code that compiles)
class File {
  Future<String> readAsString() {
    // Pure Dart code - compiles through IronDart
    return _readAsString(path);
  }
  
  // This is what needs a .NET bridge:
  external static Future<String> _readAsString(String path);
}
```

```csharp
// .NET bridge - replaces VM's C++ implementation
[DartExternal("dart:io", "File._readAsString")]
public static Task<string> ReadAsString(string path) 
    => File.ReadAllTextAsync(path);
```

### Why This Matters

1. **Less code to maintain**: Dart SDK is maintained by Google
2. **Automatic bug fixes**: Update submodule, get fixes
3. **Complete API coverage**: Every method, every edge case
4. **Test coverage**: Use Dart SDK tests directly
5. **Future-proof**: New Dart features work automatically

---

## Phase 1: Foundation (Months 1-6)

### 1.1 Project Setup and Infrastructure

#### Week 1-2: Repository Setup
- [ ] Use single mono-repo structure (this repository: `IronDart`)
- [ ] Add Dart SDK as Git submodule: `git submodule add https://github.com/dart-lang/sdk.git external/dart-sdk`
- [ ] Add Flutter as Git submodule: `git submodule add https://github.com/flutter/flutter.git external/flutter`
- [ ] Set up CI/CD pipelines (GitHub Actions)
- [ ] Configure build systems (MSBuild, .NET CLI)
- [ ] Establish coding standards and contribution guidelines
- [ ] Set up documentation infrastructure (DocFX)

#### Week 3-4: Development Environment
- [ ] Create solution structure
```
IronDart/                           # This mono-repo
├── external/                       # Git submodules
│   ├── dart-sdk/                   # Dart SDK (submodule)
│   └── flutter/                    # Flutter SDK (submodule)
├── src/
│   ├── IronDart.Kernel/           # Kernel binary reader
│   ├── IronDart.Backend/          # Kernel-to-IL compiler
│   ├── IronDart.Runtime/          # Runtime library (thin layer)
│   ├── IronDart.Hosting/          # Embedding API
│   └── IronDart.Tools/            # CLI tools
├── tests/
│   ├── IronDart.Tests/            # Unit tests
│   └── IronDart.Conformance/      # Language conformance tests
├── samples/
├── docs/
├── SPECIFICATION.md
├── IMPLEMENTATION_PLAN.md
└── LICENSE
```
- [ ] Configure NuGet package generation
- [ ] Set up benchmarking infrastructure
- [ ] Implement basic logging and diagnostics

### 1.2 Dart SDK Integration

#### Week 5-8: CFE Integration Strategy

**Key Decision**: We will invoke the Dart SDK's CFE to produce Kernel binaries, then process those in .NET.

Two approaches considered:

**Approach A: External CFE Process (Recommended for MVP)**
```
┌───────────────┐     ┌───────────────┐     ┌───────────────┐
│  Dart Source  │────▶│  dart compile │────▶│  .dill file   │
│  (.dart)      │     │  kernel       │     │  (Kernel AST) │
└───────────────┘     └───────────────┘     └───────┬───────┘
                                                  │
                                                  ▼
                                          ┌───────────────┐
                                          │  IronDart     │
                                          │  Backend      │
                                          │  (.NET)       │
                                          └───────┬───────┘
                                                  │
                                                  ▼
                                          ┌───────────────┐
                                          │  .NET Assembly│
                                          │  (.dll/.exe)  │
                                          └───────────────┘
```

- [ ] Use Dart SDK from submodule (`external/dart-sdk`)
- [ ] Create wrapper to invoke `dart compile kernel`
- [ ] Generate platform .dill for IronDart SDK libraries
- [ ] Test CFE invocation with simple Dart programs

**Approach B: Port CFE to .NET (Future)**
- Would require porting ~200K lines of Dart code
- Consider auto-translation tools (Dart → C#)
- Or run CFE through IronDart itself (self-hosting)

### 1.3 Kernel Binary Reader

#### Week 9-16: Implement Kernel Deserialization in .NET

The Kernel format is documented in `pkg/kernel/binary.md`.

- [ ] Implement binary format reader
```csharp
public class KernelReader
{
    public Component ReadComponent(Stream stream)
    {
        // Read magic number: 0x90ABCDEF
        // Read format version
        // Read string table
        // Read URI table  
        // Read source table
        // Read constant table
        // Read libraries
        return component;
    }
}
```

- [ ] Define C# classes mirroring Kernel AST
```csharp
public class Component
{
    public List<Library> Libraries { get; }
    public List<Constant> Constants { get; }
}

public class Library
{
    public Uri ImportUri { get; }
    public List<Class> Classes { get; }
    public List<Procedure> Procedures { get; }
    public List<Field> Fields { get; }
}

public class Class
{
    public string Name { get; }
    public DartType? SuperType { get; }
    public List<TypeParameter> TypeParameters { get; }
    public List<Field> Fields { get; }
    public List<Procedure> Procedures { get; }
    public List<Constructor> Constructors { get; }
}

public abstract class Expression { }
public abstract class Statement { }
public abstract class DartType { }
```

- [ ] Implement node tag dispatch (each Kernel node has a tag byte)
- [ ] Handle back-references in the binary format
- [ ] Test with Kernel files generated by official Dart SDK

### 1.4 Kernel AST Visitor Infrastructure

#### Week 17-20: Visitor Pattern Implementation
- [ ] Implement generic visitor base classes
```csharp
public abstract class TreeVisitor<T>
{
    public virtual T DefaultExpression(Expression node) => default!;
    public virtual T DefaultStatement(Statement node) => default!;
    
    public virtual T VisitMethodInvocation(MethodInvocation node) 
        => DefaultExpression(node);
    public virtual T VisitPropertyGet(PropertyGet node) 
        => DefaultExpression(node);
    public virtual T VisitVariableGet(VariableGet node) 
        => DefaultExpression(node);
    // ... 100+ node types
}

public abstract class Transformer : TreeVisitor<Node>
{
    // Transform tree in-place
}
```

- [ ] Implement AST printer for debugging
- [ ] Implement tree validator
- [ ] Create comprehensive tests

### 1.5 Basic Type System Mapping

#### Week 21-24: Type System Foundation
- [ ] Map Dart primitive types to .NET

---

## Phase 2: Core Runtime (Months 7-12)

### 2.1 IL Code Generation from Kernel

#### Week 25-32: Kernel to IL Compiler

Unlike IronPython which uses the DLR for dynamic interpretation, IronDart will primarily use **AOT compilation** from Kernel to .NET IL, similar to how dart2wasm works.

- [ ] Implement IL emitter infrastructure
```csharp
public class ILEmitter
{
    private readonly AssemblyBuilder _assembly;
    private readonly ModuleBuilder _module;
    
    public TypeBuilder DefineClass(Class dartClass);
    public MethodBuilder DefineMethod(Procedure procedure);
    public void EmitMethodBody(FunctionNode function, ILGenerator il);
}
```

- [ ] Implement expression compilation
```csharp
public class ExpressionCompiler : ExpressionVisitor<LocalBuilder?>
{
    private readonly ILGenerator _il;
    
    public override LocalBuilder? VisitIntLiteral(IntLiteral node)
    {
        _il.Emit(OpCodes.Ldc_I8, node.Value);
        return null;
    }
    
    public override LocalBuilder? VisitMethodInvocation(MethodInvocation node)
    {
        // Push receiver
        Visit(node.Receiver);
        
        // Push arguments
        foreach (var arg in node.Arguments.Positional)
            Visit(arg);
            
        // Emit call instruction
        var method = ResolveMethod(node.InterfaceTarget);
        _il.Emit(OpCodes.Callvirt, method);
        return null;
    }
    
    public override LocalBuilder? VisitPropertyGet(PropertyGet node)
    {
        Visit(node.Receiver);
        var getter = ResolveGetter(node.InterfaceTarget);
        _il.Emit(OpCodes.Callvirt, getter);
        return null;
    }
    
    public override LocalBuilder? VisitConstructorInvocation(ConstructorInvocation node)
    {
        // Push arguments
        foreach (var arg in node.Arguments.Positional)
            Visit(arg);
            
        var ctor = ResolveConstructor(node.Target);
        _il.Emit(OpCodes.Newobj, ctor);
        return null;
    }
}
```

- [ ] Implement statement compilation
```csharp
public class StatementCompiler : StatementVisitor
{
    public override void VisitIfStatement(IfStatement node)
    {
        var elseLabel = _il.DefineLabel();
        var endLabel = _il.DefineLabel();
        
        // Condition
        _expressionCompiler.Visit(node.Condition);
        _il.Emit(OpCodes.Brfalse, elseLabel);
        
        // Then branch
        Visit(node.Then);
        _il.Emit(OpCodes.Br, endLabel);
        
        // Else branch
        _il.MarkLabel(elseLabel);
        if (node.Otherwise != null)
            Visit(node.Otherwise);
            
        _il.MarkLabel(endLabel);
    }
    
    public override void VisitForStatement(ForStatement node)
    {
        // Variable declarations
        foreach (var decl in node.Variables)
            DeclareVariable(decl);
            
        var loopStart = _il.DefineLabel();
        var loopEnd = _il.DefineLabel();
        
        _il.MarkLabel(loopStart);
        
        // Condition check
        if (node.Condition != null)
        {
            _expressionCompiler.Visit(node.Condition);
            _il.Emit(OpCodes.Brfalse, loopEnd);
        }
        
        // Body
        Visit(node.Body);
        
        // Updates
        foreach (var update in node.Updates)
            _expressionCompiler.Visit(update);
            
        _il.Emit(OpCodes.Br, loopStart);
        _il.MarkLabel(loopEnd);
    }
}
```

#### Week 33-36: Dynamic Dispatch Support

For `dynamic` typed expressions, we need DLR-style dispatch:

- [ ] Implement dynamic call sites for `dynamic` type
```csharp
public class DynamicCallSiteFactory
{
    public static CallSite<Func<CallSite, object, object>> CreateGetMember(string name)
    {
        return CallSite<Func<CallSite, object, object>>.Create(
            new DartGetMemberBinder(name));
    }
    
    public static CallSite<Func<CallSite, object, object[], object>> CreateInvoke()
    {
        return CallSite<Func<CallSite, object, object[], object>>.Create(
            new DartInvokeBinder());
    }
}
```

- [ ] Implement custom binders for Dart semantics
- [ ] Cache call sites for performance

### 2.2 dart:core - Compile Dart, Bridge Primitives

**APPROACH**: Compile actual `sdk/lib/core/*.dart` through IronDart. Only implement thin bridges for primitives.

#### Week 33-40: Core Library

**Step 1: Compile sdk/lib/core through IronDart**
- [ ] Compile dart:core source to .NET IL
- [ ] Verify all classes compile: Object, List, Map, Set, etc.
- [ ] Run dart:core tests to validate

**Step 2: Primitive Type Bridges (C# only where needed)**
```csharp
// These are the ONLY C# implementations needed for dart:core
// Everything else compiles from Dart source

// Primitive bridges (internal, not public API)
internal static class PrimitiveBridge
{
    // int operations that need CLR primitive
    public static long IntParse(string s) => long.Parse(s);
    public static long IntBitwise(long a, long b, Op op) => ...;
    
    // String backed by System.String
    public static string StringConcat(string a, string b) => a + b;
    
    // Double operations
    public static double DoubleParse(string s) => double.Parse(s);
}
```

- [ ] Bridge `int` to Int64 (arithmetic, bitwise, parse)
- [ ] Bridge `double` to Double (IEEE 754 operations)
- [ ] Bridge `String` to System.String
- [ ] Bridge `bool` to Boolean

**What compiles from Dart source (NOT reimplemented):**
- `List<E>` - pure Dart (backed by _GrowableList)
- `Map<K,V>` - pure Dart (backed by _InternalLinkedHashMap)
- `Set<E>` - pure Dart
- `Iterable<E>` - pure Dart
- `Duration` - pure Dart
- `DateTime` - pure Dart (may need native time bridge)
- `Uri` - pure Dart
- `RegExp` - pure Dart (needs native regex bridge)
- All exception classes - pure Dart
- `StringBuffer` - pure Dart

### 2.3 dart:async - Compile Dart, Bridge Scheduler

**APPROACH**: Compile actual `sdk/lib/async/*.dart`. Only implement scheduler/timer bridges.

#### Week 41-44: Async Support

**Step 1: Compile sdk/lib/async through IronDart**
- [ ] Compile dart:async source to .NET IL
- [ ] Future, Stream, Completer, etc. all compile from Dart

**Step 2: Scheduler Bridge (C# only where needed)**
```csharp
// Timer/scheduler integration with .NET
internal static class AsyncBridge
{
    // Zone scheduling backed by .NET
    public static void ScheduleMicrotask(Action callback)
    {
        // Use .NET's SynchronizationContext or similar
        Task.Run(callback);
    }
    
    public static IDisposable CreateTimer(Duration duration, Action callback)
    {
        var timer = new System.Threading.Timer(_ => callback());
        timer.Change(duration.ToTimeSpan(), Timeout.InfiniteTimeSpan);
        return timer;
    }
}
```

**What compiles from Dart source (NOT reimplemented):**
- `Future<T>` - pure Dart
- `Stream<T>` - pure Dart
- `Completer<T>` - pure Dart
- `StreamController<T>` - pure Dart
- `Zone` - pure Dart (needs scheduler bridge)
- async/await desugaring - handled by CFE

### 2.4 Pure Dart Libraries (Compile Only)

#### Week 45-48: Libraries That Need NO C# Code

**dart:collection** - Compile from source
- [ ] Compile sdk/lib/collection through IronDart
- [ ] All implementations are pure Dart

**dart:convert** - Compile from source
- [ ] Compile sdk/lib/convert through IronDart
- [ ] JsonCodec, Utf8Codec, Base64Codec - all pure Dart

**dart:math** - Compile from source, bridge Random
- [ ] Compile sdk/lib/math through IronDart
- [ ] Bridge: `Random` needs .NET's System.Random for seed

**dart:typed_data** - Compile from source, bridge memory
- [ ] Compile sdk/lib/typed_data through IronDart
- [ ] Bridge: ByteBuffer backed by .NET byte[]

---

## Phase 3: I/O and Platform (Months 13-18)

### 3.1 dart:io - Compile Dart, Bridge Native I/O

**APPROACH**: Compile `sdk/lib/io/*.dart` through IronDart. Implement native bridges for system calls.

#### Week 49-56: File System and I/O

**Step 1: Compile sdk/lib/io through IronDart**
- [ ] Compile dart:io source to .NET IL
- [ ] Most of dart:io is pure Dart wrapping native calls

**Step 2: Native I/O Bridges (C# required for system calls)**
```csharp
// Native bridges for dart:io - these replace VM natives
internal static class IONativeBridge
{
    // File system natives
    public static bool FileExists(string path) => File.Exists(path);
    public static byte[] FileReadBytes(string path) => File.ReadAllBytes(path);
    public static void FileWriteBytes(string path, byte[] bytes) => File.WriteAllBytes(path, bytes);
    public static string[] DirectoryList(string path) => Directory.GetFileSystemEntries(path);
    
    // Process natives
    public static int ProcessStart(string executable, string[] args) => ...;
    
    // Environment natives  
    public static string GetEnvironmentVariable(string name) => Environment.GetEnvironmentVariable(name);
    public static IDictionary<string, string> GetEnvironment() => Environment.GetEnvironmentVariables();
}
```

**What compiles from Dart source:**
- `File` - Dart wrapper around native bridge
- `Directory` - Dart wrapper around native bridge
- `IOSink`, `Stream` wrappers - pure Dart
- `Platform` - Dart class (needs native bridge for values)

- [ ] Implement native file system bridge
- [ ] Implement native directory bridge
- [ ] Implement Platform natives (OS, environment)
- [ ] Implement Process natives (spawn, stdin/stdout)

#### Week 57-60: Networking

**Native socket bridge:**
```csharp
internal static class SocketNativeBridge
{
    public static IntPtr SocketCreate(int family, int type) => ...;
    public static void SocketConnect(IntPtr socket, string host, int port) => ...;
    public static int SocketRead(IntPtr socket, byte[] buffer) => ...;
    public static void SocketWrite(IntPtr socket, byte[] data) => ...;
    public static void SocketClose(IntPtr socket) => ...;
}
```

- [ ] Implement Socket natives
- [ ] HTTP client/server (pure Dart, uses Socket)
- [ ] WebSocket (pure Dart, uses Socket)
- [ ] SecureSocket (needs TLS bridge)

### 3.2 dart:isolate - Compile Dart, Bridge Threading

**APPROACH**: Compile `sdk/lib/isolate/*.dart`. Bridge with .NET threading primitives.

#### Week 61-64: Concurrency

**Step 1: Compile sdk/lib/isolate through IronDart**
- [ ] Compile dart:isolate source to .NET IL

**Step 2: Threading Bridge**
```csharp
internal static class IsolateNativeBridge
{
    // Each isolate runs in its own .NET Task with isolated heap
    public static long SpawnIsolate(object entryPoint, object message)
    {
        var channel = Channel.CreateUnbounded<object>();
        var task = Task.Run(() => RunIsolate(entryPoint, message, channel));
        return RegisterIsolate(task, channel);
    }
    
    public static void SendMessage(long portId, object message)
    {
        var channel = GetChannel(portId);
        channel.Writer.TryWrite(SerializeMessage(message));
    }
}
```

- [ ] Isolate spawn via Task
- [ ] SendPort/ReceivePort via Channels
- [ ] Message serialization (copy semantics)
- [ ] Isolate termination

### 3.3 dart:clr - .NET Interop (NEW - IronDart specific)

#### Week 65-72: CLR Integration
- [ ] Assembly loading and reflection
```csharp
// dart:clr API
class Clr {
    static void addReference(String assemblyName);
    static dynamic import(String namespace);
    static T createInstance<T>(String typeName, List args);
    static dynamic getStaticMember(String typeName, String memberName);
}
```

- [ ] Type mapping and conversion
- [ ] Event subscription
- [ ] Property access (get/set)
- [ ] Indexer support
- [ ] Extension method discovery
- [ ] Generic type instantiation
- [ ] Delegate creation from Dart functions

---

## Phase 4: Tooling (Months 19-24) ✅ COMPLETED

### 4.1 Command-Line Tools ✅

#### Week 73-80: CLI Implementation
- [x] Main CLI entry point (`Program.cs` with command dispatch)
- [x] `irondart run` - Script execution (via `RunCommand.cs`)
- [x] `irondart compile` - AOT compilation (via `CompileCommand.cs`)
- [x] `irondart analyze` - Static analysis (via `AnalyzeCommand.cs`)
- [x] `irondart format` - Code formatting (via `FormatCommand.cs`)
- [x] `irondart test` - Test runner (via `TestCommand.cs`)
- [x] `irondart version` - Version information (via `VersionCommand.cs`)
- [x] `irondart pub` - Package management (via `PubCommand.cs`)
- [x] `irondart lsp` - Language Server (via `LspCommand.cs`)

### 4.2 Package Manager ✅

#### Week 81-84: Pub Compatibility
- [x] pubspec.yaml parsing (`PubSpec.cs`)
- [x] Package resolution algorithm (`PackageResolver.cs`)
- [x] pub.dev API integration (`PubDevClient.cs`)
- [x] Local package caching (`PackageCache.cs`)
- [x] Version constraint solving (`VersionConstraint.cs`, `VersionComparer.cs`)
- [x] Lock file generation (`LockFile.cs`)

### 4.3 Language Server ✅

#### Week 85-92: LSP Implementation
- [x] Language Server Protocol implementation (`DartLanguageServer.cs`)
- [x] LSP message types (`LspTypes.cs`)
- [x] Code completion (keywords, types, snippets)
- [x] Hover information (documentation for keywords and types)
- [x] Document symbols
- [x] Diagnostics (TODO/FIXME detection)
- [ ] Go to definition (partial - infrastructure ready)
- [ ] Find references (partial - infrastructure ready)
- [ ] Code actions / Quick fixes (partial)
- [ ] Rename refactoring (partial)

### 4.4 IDE Extensions

#### Week 93-96: Editor Integration
- [ ] Visual Studio Code extension
  - Syntax highlighting
  - IntelliSense via LSP
  - Debugging support
  - Hot reload integration
  
- [ ] Visual Studio extension
  - Project templates
  - Solution integration
  - Debugger visualizers

---

## Phase 5: Flutter Support (Months 19-24)

**Key Insight**: Use the actual Flutter engine native libraries. IronDart compiles Dart code to .NET IL, but rendering uses Flutter's native engine DLLs via P/Invoke.

### 5.1 Flutter Engine Integration

Flutter desktop apps use a native engine library (`flutter_engine.dll` on Windows, `libflutter_engine.so` on Linux, `libflutter_engine.dylib` on macOS). We integrate with this same engine via P/Invoke.

**The flow:**
```
Flutter Widget (Dart → compiled to .NET IL by IronDart)
    → Rendering (Dart → .NET IL)
    → dart:ui Canvas (calls external functions)
    → FlutterEngineNative P/Invoke
    → flutter_engine.dll (native Skia/Impeller rendering)
```

#### Week 73-80: Flutter Engine P/Invoke Bindings

```csharp
// P/Invoke bindings to Flutter engine native library
public static class FlutterEngineApi
{
    [DllImport("flutter_engine")]
    public static extern FlutterEngineResult FlutterEngineRun(
        ref FlutterRendererConfig config,
        ref FlutterProjectArgs args,
        out IntPtr engine);
    
    [DllImport("flutter_engine")]
    public static extern FlutterEngineResult FlutterEngineSendWindowMetricsEvent(
        IntPtr engine,
        ref FlutterWindowMetricsEvent event_);
    
    [DllImport("flutter_engine")]
    public static extern FlutterEngineResult FlutterEngineSendPointerEvent(
        IntPtr engine,
        ref FlutterPointerEvent event_,
        nuint events_count);
}
```

- [x] Define Flutter engine struct types (FlutterRendererConfig, FlutterProjectArgs, etc.)
- [x] P/Invoke declarations for engine lifecycle (Run, Shutdown, RunTask)
- [x] P/Invoke declarations for input events (pointer, keyboard)
- [x] P/Invoke declarations for window metrics
- [x] Platform message channel support

#### Week 81-84: Embedder Implementation

```csharp
// .NET embedder that hosts Flutter engine
public class FlutterEmbedder : IDisposable
{
    private IntPtr _engine;
    
    public void Run(string assetsPath, string icuDataPath)
    {
        var config = new FlutterRendererConfig { /* OpenGL/Vulkan config */ };
        var args = new FlutterProjectArgs
        {
            assets_path = assetsPath,
            icu_data_path = icuDataPath,
        };
        FlutterEngineApi.FlutterEngineRun(ref config, ref args, out _engine);
    }
    
    public void SendPointerEvent(double x, double y, FlutterPointerPhase phase);
    public void SendWindowMetrics(int width, int height, double pixelRatio);
}
```

- [x] FlutterEmbedder class wrapping engine lifecycle
- [x] OpenGL/software renderer configuration
- [x] AOT snapshot loading support
- [x] Platform channel messaging

#### Week 85-88: Window Integration

- [x] Platform-specific window creation (Win32, GTK, Cocoa abstraction)
- [x] Input event forwarding (pointer, keyboard, scroll)
- [x] Window resize/DPI handling
- [x] VSync and frame scheduling
- [x] Cursor and accessibility support

### 5.2 Running Flutter Apps

#### Week 89-92: CLI Integration

```bash
# Run Flutter app with IronDart
irondart flutter run my_app/

# Build Flutter app
irondart flutter build my_app/ -o output/

# The build process:
# 1. Run 'flutter build bundle' (uses Dart SDK)
# 2. Copy flutter_engine native libraries
# 3. Package assets, AOT snapshots, and ICU data
```

- [ ] `irondart flutter run` command
- [ ] `irondart flutter build` command
- [ ] Asset bundling from Flutter build
- [ ] Native library deployment

### 5.3 Flutter Build Integration

#### Week 93-96: Build Pipeline

- [ ] Integration with `flutter build bundle`
- [ ] AOT snapshot packaging
- [ ] ICU data bundling
- [ ] Platform-specific packaging (MSIX, DMG, AppImage)

### 5.4 What We Use vs. What We Implement

| Component | Approach |
|-----------|----------|
| Flutter Framework | Runs as Dart code (via Dart VM in engine) |
| dart:ui | Flutter engine provides this |
| Skia/Impeller rendering | Flutter engine native library |
| Platform channels | P/Invoke bridge to engine |
| **Embedder** | **Implemented in C# (this phase)** |
| **Window management** | **Implemented in C# (this phase)** |
| **Input handling** | **Implemented in C# (this phase)** |
| Platform embedder (C++) | Replaced by simple .NET host |

**Total Flutter-specific native code: ~5,000 lines** (just dart:ui)  
**vs Flutter engine C++ code: ~500,000+ lines**

---

## Phase 6: Production Readiness (Months 25-30)

### 6.1 Performance Optimization

#### Week 97-100: Compilation Optimization
- [ ] Profile-guided optimization
- [ ] Method inlining
- [ ] Devirtualization
- [ ] Tree shaking (leverage Dart TFA)

#### Week 101-104: Runtime Optimization
- [ ] Object allocation optimization
- [ ] Call site caching improvements
- [ ] Memory pooling
- [ ] GC tuning for Dart patterns

### 6.2 Testing and Conformance

#### Week 105-112: Test Suite
- [ ] Run Dart SDK test suite (language tests)
- [ ] Run Flutter test suite on IronDart
- [ ] Performance benchmark suite
- [ ] Memory leak tests
- [ ] Stress tests

### 6.3 Documentation

#### Week 113-116: Documentation
- [ ] API documentation
- [ ] Migration guides
- [ ] Tutorial series
- [ ] Sample applications
- [ ] Architecture documentation

### 6.4 Community and Release

#### Week 117-120: Release Preparation
- [ ] NuGet package publishing
- [ ] Installer creation (MSI, PKG, DEB)
- [ ] Release notes
- [ ] Community guidelines
- [ ] Support channels setup
- [ ] Website and branding

---

## Resource Requirements

### Team Structure

| Role | Count | Responsibilities |
|------|-------|------------------|
| Project Lead | 1 | Architecture, coordination |
| Backend Engineers | 2 | Kernel reader, IL emitter |
| Runtime Engineers | 1 | .NET runtime, GC integration |
| Native Bridge Developers | 2 | dart:io, dart:isolate, dart:ui bindings |
| Tools Engineers | 1 | CLI, IDE extensions |

**Note**: By compiling everything from Dart (including dart:ui), we minimize team requirements:
- No "Compiler Engineers" needed - CFE handles parsing/type checking
- No "SDK Developers" for reimplementation - we compile SDK source
- No "Graphics Engineers" for dart:ui reimplementation - we only write ~1,000 lines of native bindings
- "Native Bridge Developers" focus on small binding layers (~4,000 lines total)

### Infrastructure

- GitHub (this mono-repo)
- GitHub Actions for CI/CD
- Performance benchmarking servers
- Multi-platform build agents (Windows, macOS, Linux)

### Dependencies

| Dependency | Purpose | Source | License |
|------------|---------|--------|---------|
| **Dart SDK** | CFE, SDK libraries, dart:* source | `external/dart-sdk` (submodule) | BSD-3-Clause |
| **Flutter** | Framework, dart:ui source | `external/flutter` (submodule) | BSD-3-Clause |
| System.Reflection.Emit | IL generation | NuGet | MIT |
| System.Reflection.Metadata | Assembly metadata | NuGet | MIT |
| Microsoft.CSharp | DLR support (for dynamic) | NuGet | MIT |
| SkiaSharp | Graphics for dart:ui bindings | NuGet | MIT |
| Avalonia (optional) | Cross-platform windowing | NuGet | MIT |

---

## Risk Assessment

### Technical Risks

| Risk | Impact | Likelihood | Mitigation |
|------|--------|------------|------------|
| Dart language changes | **Low** | Medium | CFE handles parsing - we only update IL backend |
| Performance gaps | High | Medium | Early benchmarking, optimization focus |
| Kernel format changes | Medium | Low | Track Dart releases, version detection |
| DLR limitations for dynamic | Medium | Low | Custom binder implementations |

### Project Risks

| Risk | Impact | Likelihood | Mitigation |
|------|--------|------------|------------|
| Scope creep | High | Medium | Strict phase gates |
| Resource constraints | Medium | Medium | Smaller team needed with CFE reuse |
| Flutter evolution | Medium | High | Track Flutter releases |
| CFE API changes | Low | Low | Pin to stable Dart SDK versions |

### Risks Eliminated by CFE Reuse

| Previously Identified Risk | Status |
|---------------------------|--------|
| Language compatibility issues | ✅ Eliminated - CFE guarantees compatibility |
| Parser bugs | ✅ Eliminated - Using battle-tested CFE |
| Type system correctness | ✅ Eliminated - CFE handles type checking |
| New language feature support | ✅ Eliminated - CFE updated by Dart team |

---

## Success Metrics

### Phase 1-2 (Foundation)
- [ ] Successfully read and process Kernel .dill files
- [ ] Compile dart:core from Dart SDK source
- [ ] 90%+ dart:core test pass rate (using Dart SDK tests)
- [ ] Basic "Hello World" execution via Kernel→IL

### Phase 3-4 (Platform)
- [ ] dart:io compiles + native bridges work
- [ ] Working package manager
- [ ] IDE integration functional

### Phase 5 (Flutter)
- [ ] Flutter "counter" app compiles and runs on IronDart
- [ ] All Flutter widgets compile (they're just Dart code)
- [ ] dart:ui fully functional via SkiaSharp
- [ ] Cross-platform host (Win/Mac/Linux)

### Phase 6 (Production)
- [ ] Performance within 2x of native Dart
- [ ] 95%+ test conformance
- [ ] Production deployments

---

## Milestones Summary

| Milestone | Target | Key Deliverable |
|-----------|--------|-----------------|
| M1: Alpha | Month 8 | Core runtime, basic Kernel→IL execution |
| M2: Beta | Month 16 | Full tooling, package support |
| M3: RC | Month 24 | Flutter support, cross-platform |
| M4: 1.0 | Month 30 | Production ready |

**Timeline Comparison:**

| Approach | Estimated Duration | Risk | C# Code Required |
|----------|-------------------|------|------------------|
| Build compiler from scratch | 36-48 months | High | ~500K lines |
| Reimplement all SDK + dart:ui | 30-36 months | Medium | ~200K lines |
| **Compile everything + bindings** | **24-30 months** | **Low** | **~15K lines** |

**C# Code Breakdown:**
- Kernel reader: ~3,000 lines
- IL backend: ~8,000 lines
- Native bindings (all dart:* libraries): ~4,000 lines
- **Total: ~15,000 lines**

---

## Getting Started

### Prerequisites
```bash
# Required tools
- .NET 8.0 SDK or later
- Git (with submodule support)
- PowerShell 7+ or Bash
- Visual Studio 2022 or VS Code with C# extension
```

### Building from Source
```bash
# Clone with submodules
git clone --recursive https://github.com/user/IronDart.git
cd IronDart

# Or if already cloned, initialize submodules
git submodule update --init --recursive

# Build
dotnet restore
dotnet build
dotnet test
```

### Repository Structure After Clone
```
IronDart/
├── external/
│   ├── dart-sdk/      # Dart SDK (submodule from dart-lang/sdk)
│   └── flutter/       # Flutter (submodule from flutter/flutter)
├── src/
│   └── ...
└── ...
```

### Running IronDart
```bash
# After build
./artifacts/irondart run samples/hello.dart
```

---

## Contributing

We welcome contributions! See [CONTRIBUTING.md](CONTRIBUTING.md) for guidelines.

### Areas Needing Help
- Native bridges for dart:io, dart:isolate
- dart:ui SkiaSharp implementation
- Test suite execution (running Dart SDK tests)
- Documentation
- Performance optimization
- Cross-platform testing

### What NOT to Contribute
- Reimplementations of pure Dart libraries (we compile them!)
- Alternative implementations of dart:async, dart:collection, etc.
- Anything that duplicates existing Dart SDK code

---

## License

Apache License 2.0 - see [LICENSE](LICENSE) for details.

---

## Contact

- GitHub Discussions: https://github.com/user/IronDart/discussions
- Discord: (TBD)
- Twitter: @IronDartLang (TBD)
