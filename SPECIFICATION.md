# IronDart Specification

## Executive Summary

IronDart is a comprehensive implementation of the Dart programming language and SDK running on the .NET Common Language Runtime (CLR). Following the successful model established by IronPython and IronRuby, IronDart brings Dart's powerful language features and Flutter's cross-platform UI framework to the .NET ecosystem, enabling seamless interoperability between Dart code and .NET libraries.

## Why Not Just Embed the Dart VM?

The Dart VM (`runtime/vm/`) is ~200,000+ lines of C++ that already implements everything: JIT compilation, AOT compilation, garbage collection, isolates, and all dart:* libraries. Why not just embed it via P/Invoke?

### Option 1: Embed Dart VM as Native Library

```
.NET Application → P/Invoke → libdart.so/dart.dll → Dart VM (C++)
```

**Pros:**
- 100% Dart compatibility (it IS the Dart VM)
- All dart:* libraries work perfectly
- FFI works as expected
- Minimal development effort

**Cons:**
- **No .NET interop** - Dart objects live in C++ heap, .NET objects live in CLR heap
- Two garbage collectors running simultaneously
- Cannot call .NET methods from Dart or vice versa
- Just "Dart running beside .NET", not "Dart on .NET"
- No access to .NET ecosystem (NuGet, ASP.NET, Entity Framework, etc.)

### Option 2: IronDart Approach (Kernel → .NET IL)

```
Dart Source → CFE → Kernel → IronDart Backend → .NET IL → CLR
```

**Pros:**
- **True .NET citizen** - Dart compiles to .NET IL, runs on CLR
- **Full interop** - Call .NET from Dart, call Dart from .NET
- Dart objects ARE .NET objects (System.Object)
- Single garbage collector (CLR GC)
- Access to entire .NET ecosystem
- AOT compilation via .NET Native/NativeAOT

**Cons:**
- Must implement native bridges for `external` functions
- More development effort upfront
- Some edge cases may behave slightly differently

### Option 3: Hybrid (VM Embedding + IL Compilation)

Could we use both? Theoretically:
- Use Dart VM for maximum compatibility
- Generate .NET wrappers that P/Invoke into VM
- Complicated interop layer

**Verdict: Not practical.** The complexity of bridging two memory models outweighs benefits.

### Our Choice: Option 2

IronDart compiles Dart to .NET IL because the goal is **interoperability**, not just "running Dart". The value proposition is:

```csharp
// C# code calling Dart
var dartList = new DartList<int>([1, 2, 3]);  // Dart List<int>
var csharpList = dartList.ToList();            // System.Collections.Generic.List<int>

// Call .NET from Dart
import 'dart:clr';
final httpClient = ClrType.of('System.Net.Http', 'HttpClient')();
final response = await httpClient.GetStringAsync('https://example.com');
```

This bidirectional interop is ONLY possible if Dart code runs as .NET IL on the CLR.

## 1. Project Overview

### 1.1 Vision

IronDart aims to be a fully compatible implementation of the Dart language specification that:
- Reuses the official Dart SDK's Common Front-End (CFE) and Kernel IR
- Compiles Kernel AST to .NET IL (similar to dart2js → JavaScript, dart2wasm → WebAssembly)
- **Runs actual Dart SDK source code** - only implements native bridges where truly required
- Provides seamless interoperability with .NET libraries and frameworks
- Enables Flutter applications to run on .NET platforms
- Allows .NET applications to embed and execute Dart code
- Supports both JIT execution and AOT compilation to .NET assemblies

### 1.2 Goals

1. **Language Compatibility**: Full implementation of Dart 3.x language specification
2. **SDK Compatibility**: Run Dart SDK libraries (not reimplement them)
3. **Flutter Support**: Compile Flutter framework (not port it)
4. **Interoperability**: Bidirectional .NET/Dart interop
5. **Performance**: Competitive performance with native Dart VM
6. **Tooling**: Complete development toolchain integration

### 1.3 Core Philosophy: Run Dart First, Reimplement Last

**CRITICAL PRINCIPLE**: For every Dart SDK library, we MUST first attempt to compile and run the actual Dart source code. Only implement C# code where absolutely necessary (native I/O, system calls, graphics).

| Approach | When to Use |
|----------|-------------|
| **Compile Dart** | Pure Dart code (collections, async, convert, math) |
| **Bridge + Compile** | Dart code with native calls (io, isolate) |
| **Native C#** | No Dart source exists (dart:ui, dart:clr) |

### 1.4 Non-Goals (Initial Release)

- Browser-based execution (web target)
- Full dart:ffi compatibility (replaced with .NET P/Invoke)
- 100% package compatibility with pub.dev ecosystem

### 1.5 Repository Structure

IronDart uses a **mono-repo** structure with Dart SDK and Flutter as Git submodules:

```
IronDart/                           # This repository
├── external/                       # Git submodules
│   ├── dart-sdk/                   # git submodule: dart-lang/sdk
│   └── flutter/                    # git submodule: flutter/flutter
├── src/
│   ├── IronDart.Kernel/           # Kernel binary reader
│   ├── IronDart.Backend/          # Kernel-to-IL compiler
│   ├── IronDart.Runtime/          # Native bridges (thin layer)
│   ├── IronDart.Hosting/          # Embedding API
│   └── IronDart.Tools/            # CLI tools
├── tests/
├── samples/
├── docs/
├── SPECIFICATION.md
├── IMPLEMENTATION_PLAN.md
└── LICENSE
```

## 2. Architecture

### 2.1 Key Insight: Reusing Dart SDK Infrastructure

**Critical Design Decision**: IronDart will NOT reimplement the Dart compiler from scratch. Instead, we leverage the existing Dart SDK's **Common Front-End (CFE)** and **Kernel IR** - the same infrastructure used by dart2js, dart2wasm, and the Dart VM.

The Dart SDK compilation pipeline works as follows:

```
┌─────────────────┐      ╔═════════════╗      ┌────────────────┐
│  Dart Source    │      ║  CFE        ║      │  Kernel AST    │
│  (.dart files)  │─────▶║  (front_end)║─────▶│  (.dill files) │
└─────────────────┘      ╚═════════════╝      └────────────────┘
                                                      │
                    ┌─────────────────────────────────┼─────────────────────────────────┐
                    │                                 │                                 │
                    ▼                                 ▼                                 ▼
           ╔═════════════════╗              ╔═════════════════╗              ╔═════════════════╗
           ║    dart2js      ║              ║    dart2wasm    ║              ║   IronDart      ║
           ║   (JavaScript)  ║              ║   (WebAssembly) ║              ║   (.NET IL)     ║
           ╚═════════════════╝              ╚═════════════════╝              ╚═════════════════╝
```

**IronDart becomes another backend for the Dart Kernel IR**, similar to how dart2js compiles to JavaScript and dart2wasm compiles to WebAssembly.

### 2.2 High-Level Architecture

```
┌─────────────────────────────────────────────────────────────────────────────┐
│                              IronDart Architecture                          │
├─────────────────────────────────────────────────────────────────────────────┤
│                                                                             │
│  ┌─────────────────┐  ┌─────────────────┐  ┌─────────────────────────────┐ │
│  │  Dart Source    │  │  Dart Packages  │  │  Flutter Framework          │ │
│  │  (.dart files)  │  │  (pub.dev)      │  │  (Ported to .NET)           │ │
│  └────────┬────────┘  └────────┬────────┘  └─────────────┬───────────────┘ │
│           │                    │                         │                  │
│           ▼                    ▼                         ▼                  │
│  ┌──────────────────────────────────────────────────────────────────────┐  │
│  │              Dart SDK Common Front-End (CFE) - REUSED                 │  │
│  │  ┌─────────────┐  ┌─────────────┐  ┌─────────────┐  ┌─────────────┐  │  │
│  │  │   Lexer     │─▶│   Parser    │─▶│  Semantic   │─▶│  Kernel     │  │  │
│  │  │  (pkg/      │  │ (pkg/       │  │  Analysis   │  │  Binary     │  │  │
│  │  │  _fe_anal.) │  │  front_end) │  │             │  │  (.dill)    │  │  │
│  │  └─────────────┘  └─────────────┘  └─────────────┘  └─────────────┘  │  │
│  └──────────────────────────────────────────────────────────────────────┘  │
│                                    │                                        │
│                                    ▼ Kernel AST (serialized .dill)          │
│  ┌──────────────────────────────────────────────────────────────────────┐  │
│  │                    IronDart Backend (NEW)                             │  │
│  │  ┌─────────────┐  ┌─────────────┐  ┌─────────────┐  ┌─────────────┐  │  │
│  │  │  Kernel     │─▶│   Type      │─▶│  .NET IL    │─▶│  Assembly   │  │  │
│  │  │  Reader     │  │   Mapper    │  │  Emitter    │  │  Writer     │  │  │
│  │  └─────────────┘  └─────────────┘  └─────────────┘  └─────────────┘  │  │
│  └──────────────────────────────────────────────────────────────────────┘  │
│                                    │                                        │
│                                    ▼                                        │
│  ┌──────────────────────────────────────────────────────────────────────┐  │
│  │                    Dynamic Language Runtime (DLR)                     │  │
│  │  ┌─────────────┐  ┌─────────────┐  ┌─────────────┐  ┌─────────────┐  │  │
│  │  │ Expression  │  │  Dynamic    │  │   Call      │  │   Binder    │  │  │
│  │  │   Trees     │  │   Sites     │  │   Sites     │  │   Cache     │  │  │
│  │  └─────────────┘  └─────────────┘  └─────────────┘  └─────────────┘  │  │
│  └──────────────────────────────────────────────────────────────────────┘  │
│                                    │                                        │
│                                    ▼                                        │
│  ┌──────────────────────────────────────────────────────────────────────┐  │
│  │                     IronDart Runtime Library                          │  │
│  │  ┌─────────────┐  ┌─────────────┐  ┌─────────────┐  ┌─────────────┐  │  │
│  │  │  dart:core  │  │  dart:async │  │dart:collect │  │  dart:io    │  │  │
│  │  └─────────────┘  └─────────────┘  └─────────────┘  └─────────────┘  │  │
│  │  ┌─────────────┐  ┌─────────────┐  ┌─────────────┐  ┌─────────────┐  │  │
│  │  │ dart:math   │  │dart:convert │  │ dart:typed  │  │  dart:clr   │  │  │
│  │  └─────────────┘  └─────────────┘  └─────────────┘  └─────────────┘  │  │
│  └──────────────────────────────────────────────────────────────────────┘  │
│                                    │                                        │
│                                    ▼                                        │
│  ┌──────────────────────────────────────────────────────────────────────┐  │
│  │                      .NET Common Language Runtime                     │  │
│  │         .NET 8.0+ / .NET Framework 4.8 / .NET Standard 2.0           │  │
│  └──────────────────────────────────────────────────────────────────────┘  │
│                                                                             │
└─────────────────────────────────────────────────────────────────────────────┘
```

### 2.3 Core Components

#### 2.3.1 Dart SDK Components (REUSED)

These components are taken directly from the Dart SDK:

| Package | Purpose | Source |
|---------|---------|--------|
| `pkg/front_end` | Common Front-End (CFE) - lexer, parser, type checker | Dart SDK |
| `pkg/kernel` | Kernel AST definitions and serialization | Dart SDK |
| `pkg/_fe_analyzer_shared` | Shared analysis infrastructure | Dart SDK |
| `pkg/vm` | VM-specific Kernel transformations | Dart SDK (modified) |

**Benefits of reusing CFE:**
- 100% language compatibility - same parser used by official Dart
- Automatic support for new Dart language features
- Proven, battle-tested codebase
- Reduced maintenance burden
- Access to Type Flow Analysis (TFA) for optimization

#### 2.3.2 IronDart Backend (NEW)

The IronDart backend transforms Kernel AST into .NET IL:

- **Kernel Reader**: Deserializes Kernel binary (.dill) files
- **Type Mapper**: Maps Dart types to .NET CLR types
- **IL Emitter**: Generates .NET IL instructions from Kernel nodes
- **Assembly Writer**: Produces .NET assemblies (.dll/.exe)

```csharp
// IronDart Backend - Kernel to IL transformation
public class KernelToILCompiler : TreeVisitor<ILInstruction>
{
    public override ILInstruction VisitMethodInvocation(MethodInvocation node)
    {
        // Emit IL for method call based on Kernel node
        var target = Visit(node.receiver);
        var args = node.arguments.Select(Visit);
        return EmitCall(node.interfaceTarget, target, args);
    }
    
    public override ILInstruction VisitPropertyGet(PropertyGet node)
    {
        // Property access -> IL ldflda/call
    }
}
```

#### 2.3.3 Dynamic Language Runtime Integration

IronDart leverages the DLR for:

- **Dynamic Dispatch**: Late-bound method calls and property access
- **Expression Trees**: Compilation of Dart expressions to .NET
- **Call Site Caching**: Performance optimization for dynamic calls
- **Interop Protocol**: .NET/Dart object interoperability

#### 2.3.4 SDK Libraries - Compile Dart, Bridge Natives

**CRITICAL INSIGHT**: The Dart SDK is almost entirely pure Dart code. The boundary between "code that compiles" and "code that needs implementation" is exactly the `external` keyword.

```dart
// In sdk/lib/core/list.dart - THIS ALL COMPILES TO .NET IL
abstract class List<E> implements Iterable<E> {
  factory List.filled(int length, E fill) {
    // Pure Dart code - just compiles
    return _GrowableList<E>.filled(length, fill);
  }
  
  void add(E value);
  E removeAt(int index);
  // ... hundreds more lines of pure Dart
}

// Eventually, deep in the implementation:
@patch
class _GrowableList<E> {
  @pragma("vm:external-name", "List_getLength")
  external int get length;  // <-- HERE! This needs .NET implementation
  
  @pragma("vm:external-name", "List_getIndexed") 
  external E operator [](int index);  // <-- And here
}
```

**What `external` means:**
- The Dart code declares a signature but NO implementation
- In the VM, C++ code in `runtime/lib/` implements these
- In IronDart, C# code implements these

**The numbers are small:**

| Library | Total Dart code | `external` functions | % External |
|---------|----------------|---------------------|------------|
| dart:core | ~10,000 lines | ~50 | 0.5% |
| dart:async | ~5,000 lines | ~20 | 0.4% |
| dart:io | ~8,000 lines | ~80 | 1.0% |
| dart:ui | ~3,000 lines | ~80 | 2.7% |

**We compile 97-99.5% of the Dart code.** We only implement the `external` functions.

**Native Bridge Architecture:**
```csharp
// Native bridges replace VM "external" methods
// Dart declares: @pragma("vm:external-name", "List_getLength") external int get length;
// We provide:
[DartExternal("List_getLength")]
public static int GetListLength(object list)
{
    return ((System.Collections.IList)list).Count;
}
```

#### 2.3.5 Kernel AST Processing

The Kernel IR is a high-level, typed AST that is:
- **Fully resolved**: All names are resolved to declarations
- **Type-annotated**: All expressions have inferred types
- **Desugared**: Syntactic sugar is expanded
- **Serializable**: Binary format (.dill files) for efficient loading

**Kernel Node Types Mapped to .NET:**

| Kernel Node | .NET Output |
|-------------|-------------|
| `Class` | `TypeBuilder` |
| `Procedure` | `MethodBuilder` |
| `Field` | `FieldBuilder` |
| `Constructor` | `ConstructorBuilder` |
| `FunctionNode` | Method body IL |
| `VariableDeclaration` | Local variable |
| `MethodInvocation` | `call` / `callvirt` IL |
| `PropertyGet` | `call get_X` IL |
| `ConstructorInvocation` | `newobj` IL |
| `StaticInvocation` | `call` IL (static) |
| `AsExpression` | `castclass` / `isinst` IL |
| `AwaitExpression` | State machine transformation |

#### 2.3.6 IronDart-Specific Extensions

New libraries for .NET interoperability:

- **dart:clr**: Direct CLR type access and instantiation
- **dart:wpf**: WPF integration (Windows)
- **dart:maui**: .NET MAUI integration (cross-platform)
- **dart:avalonia**: Avalonia UI integration (cross-platform)

### 2.4 Dart SDK Packages Reused

The following packages from the Dart SDK are leveraged by IronDart:

| Package | Purpose | Usage in IronDart |
|---------|---------|-------------------|
| `pkg/front_end` | Common Front-End (CFE) | Compile Dart source to Kernel |
| `pkg/kernel` | Kernel AST library | AST definitions, serialization |
| `pkg/_fe_analyzer_shared` | Shared analysis code | Scanner, parser components |
| `pkg/vm` | VM-specific transformations | TFA, tree shaking |
| `pkg/dart2wasm` | Reference for backend | Architecture patterns |

**Kernel Generation Command:**
```bash
# Generate Kernel binary from Dart source
dart compile kernel -o output.dill input.dart

# Or using the lower-level tool
dart pkg/vm/bin/gen_kernel.dart \
    --platform vm_platform_strong.dill \
    -o output.dill \
    input.dart
```

**Platform Kernel:**
IronDart needs its own platform kernel containing the .NET-specific SDK implementations:
```bash
# Generate IronDart platform kernel
dart pkg/front_end/tool/_fasta/compile_platform.dart \
    dart:core \
    sdk/lib/libraries.json \
    irondart_outline.dill \
    irondart_platform.dill \
    irondart_outline.dill
```

### 2.5 Flutter on .NET Architecture

**Key Insight**: Flutter framework AND dart:ui are both Dart code. Everything compiles through IronDart. We only implement the **native bindings** that dart:ui's `external` functions call into.

```
┌─────────────────────────────────────────────────────────────────────────────┐
│                     Flutter on IronDart Architecture                         │
├─────────────────────────────────────────────────────────────────────────────┤
│                                                                             │
│  ┌─────────────────────────────────────────────────────────────────────┐   │
│  │          Flutter Framework (COMPILED via IronDart)                   │   │
│  │  ┌───────────┐  ┌───────────┐  ┌───────────┐  ┌───────────────────┐ │   │
│  │  │  Material │  │  Cupertino│  │  Widgets  │  │  Foundation       │ │   │
│  │  │  (Dart)   │  │  (Dart)   │  │  (Dart)   │  │  (Dart)           │ │   │
│  │  └───────────┘  └───────────┘  └───────────┘  └───────────────────┘ │   │
│  │  ┌───────────┐  ┌───────────┐  ┌───────────┐  ┌───────────────────┐ │   │
│  │  │ Rendering │  │  Painting │  │  Gestures │  │  Animation        │ │   │
│  │  │  (Dart)   │  │  (Dart)   │  │  (Dart)   │  │  (Dart)           │ │   │
│  │  └───────────┘  └───────────┘  └───────────┘  └───────────────────┘ │   │
│  └─────────────────────────────────────────────────────────────────────┘   │
│                                    │                                        │
│                                    ▼ Calls into                             │
│  ┌─────────────────────────────────────────────────────────────────────┐   │
│  │           dart:ui (COMPILED via IronDart - it's Dart code!)          │   │
│  │  ┌───────────────────────────────────────────────────────────────┐  │   │
│  │  │  Canvas, Paint, Path, Image, Paragraph, Scene, Window         │  │   │
│  │  │  Source: flutter/lib/ui/*.dart → Compiled to .NET IL          │  │   │
│  │  └───────────────────────────────────────────────────────────────┘  │   │
│  │                            │                                         │   │
│  │                            ▼ external native calls                   │   │
│  │  ┌───────────────────────────────────────────────────────────────┐  │   │
│  │  │  Native Bindings (ONLY C# we implement for graphics)          │  │   │
│  │  │  ~50 external functions → SkiaSharp calls                     │  │   │
│  │  └───────────────────────────────────────────────────────────────┘  │   │
│  └─────────────────────────────────────────────────────────────────────┘   │
│                                    │                                        │
│                                    ▼                                        │
│  ┌─────────────────────────────────────────────────────────────────────┐   │
│  │                    SkiaSharp (.NET Skia binding)                     │   │
│  │         Already exists - we just call it from native bindings        │   │
│  └─────────────────────────────────────────────────────────────────────┘   │
│                                                                             │
└─────────────────────────────────────────────────────────────────────────────┘
```

**What this means:**
- Flutter framework: ~500K lines of Dart → **Compiled**
- dart:ui Dart code: ~15K lines of Dart → **Compiled**  
- dart:ui native bindings: ~50 external functions → **C# implementation** (~1,000 lines)

## 3. Language Implementation

### 3.1 Type System Mapping

#### 3.1.1 Primitive Types

| Dart Type | .NET Type | Notes |
|-----------|-----------|-------|
| int | System.Int64 | Dart int is 64-bit |
| double | System.Double | IEEE 754 |
| bool | System.Boolean | |
| String | System.String | UTF-16 |
| Null | null reference | |
| dynamic | System.Object + DLR | Late-bound |
| void | System.Void | |
| Never | Special marker | Bottom type |

#### 3.1.2 Collection Types

| Dart Type | .NET Implementation |
|-----------|---------------------|
| List<T> | IronDart.Runtime.DartList<T> : IList<T> |
| Set<T> | IronDart.Runtime.DartSet<T> : ISet<T> |
| Map<K,V> | IronDart.Runtime.DartMap<K,V> : IDictionary<K,V> |
| Iterable<T> | IEnumerable<T> adapter |

#### 3.1.3 Class and Interface Mapping

```
Dart                          .NET
────                          ────
class                    →    class (sealed by default)
abstract class           →    abstract class
interface class          →    interface + abstract class
sealed class            →    sealed class  
mixin                   →    interface + default implementation
extension               →    static class with extension methods
enum                    →    enum + extension class
typedef                 →    delegate
```

### 3.2 Async/Await Implementation

Dart's async model maps to .NET Task-based asynchronous patterns:

```
Dart                              .NET
────                              ────
Future<T>                    →    Task<T>
Stream<T>                    →    IAsyncEnumerable<T>
async/await                  →    async/await
Future.wait()                →    Task.WhenAll()
Stream.listen()              →    await foreach
Completer<T>                 →    TaskCompletionSource<T>
StreamController<T>          →    Channel<T>
```

### 3.3 Null Safety

Dart's sound null safety maps to C# nullable reference types:

```dart
// Dart
String nonNullable = "hello";
String? nullable = null;
late String lateInit;
```

```csharp
// Generated .NET
string nonNullable = "hello";      // with null checks
string? nullable = null;           // nullable reference type
Lazy<string> lateInit;             // lazy initialization wrapper
```

### 3.4 Generics

Dart generics map to .NET generics with variance support:

```
Dart                              .NET
────                              ────
<T>                          →    <T> (reified)
<T extends Base>             →    <T> where T : Base
covariant                    →    out T (covariance)
in/out variance (future)     →    in T / out T
```

### 3.5 Isolates

Dart isolates are implemented using .NET concurrency primitives:

```
Dart Isolate                     .NET Implementation
────────────                     ──────────────────
Isolate                     →    Separate AppDomain or Task with isolation
SendPort/ReceivePort        →    System.Threading.Channels
Isolate.spawn()             →    Task.Run() with message passing
compute()                   →    Task.Run() with serialization
```

## 4. Interoperability

### 4.1 Accessing .NET from Dart

```dart
// Import .NET namespaces via dart:clr
import 'dart:clr';

void main() {
  // Reference .NET assemblies
  clr.addReference('System.Windows.Forms');
  
  // Import namespaces
  var Forms = clr.import('System.Windows.Forms');
  
  // Create .NET objects
  var form = Forms.Form();
  form.Text = 'Hello from IronDart!';
  
  // Call static methods
  Forms.Application.Run(form);
  
  // Use LINQ
  var numbers = [1, 2, 3, 4, 5];
  var linq = clr.import('System.Linq.Enumerable');
  var evens = linq.Where(numbers, (n) => n % 2 == 0);
}
```

### 4.2 Accessing Dart from .NET

```csharp
// C# code using IronDart
using IronDart.Hosting;

var engine = Dart.CreateEngine();
var scope = engine.CreateScope();

// Execute Dart code
engine.Execute(@"
    String greet(String name) => 'Hello, $name!';
", scope);

// Call Dart functions from C#
dynamic greet = scope.GetVariable("greet");
Console.WriteLine(greet("World")); // Output: Hello, World!

// Load Dart packages
engine.LoadPackage("package:http/http.dart");
```

### 4.3 Type Conversions

Automatic conversions between Dart and .NET types:

| Dart Type | .NET Type | Conversion |
|-----------|-----------|------------|
| int | int, long, Int32, Int64 | Automatic |
| double | double, float | Automatic |
| String | string | Automatic |
| bool | bool | Automatic |
| List<T> | IList<T>, T[] | Automatic |
| Map<K,V> | IDictionary<K,V> | Automatic |
| Function | Delegate, Func<>, Action<> | Explicit |
| DateTime (dart) | System.DateTime | Automatic |

## 5. Flutter Implementation

### 5.1 dart:ui - Compiled from Dart, Native Bindings Only

**dart:ui is Dart code** located in `flutter/lib/ui/`. We compile it through IronDart like everything else.

The only C# code needed is implementing the `external` native functions that dart:ui calls:

```dart
// In flutter/lib/ui/painting.dart (COMPILED, not reimplemented)
class Canvas {
  // This Dart code compiles to .NET IL
  void drawRect(Rect rect, Paint paint) {
    _drawRect(rect.left, rect.top, rect.right, rect.bottom, paint._objects, paint._data);
  }
  
  // This external function needs a native binding
  @Native('Canvas::drawRect')
  external void _drawRect(double left, double top, double right, double bottom, 
                          List<Object?>? paintObjects, ByteData paintData);
}
```

```csharp
// Native binding in C# (~1,000 lines total for all dart:ui natives)
internal static class CanvasNatives
{
    [DartNative("Canvas::drawRect")]
    public static void DrawRect(IntPtr canvasHandle, double left, double top, 
                                double right, double bottom, object?[]? paintObjects, byte[] paintData)
    {
        var canvas = GetCanvas(canvasHandle);
        var rect = new SKRect((float)left, (float)top, (float)right, (float)bottom);
        var paint = DecodePaint(paintObjects, paintData);
        canvas.DrawRect(rect, paint);
    }
}
```

**dart:ui native bindings needed:**

| Category | External Functions | C# Lines (approx) |
|----------|-------------------|-------------------|
| Canvas | ~20 functions | ~300 lines |
| Paint | ~10 functions | ~150 lines |
| Path | ~15 functions | ~200 lines |
| Image | ~10 functions | ~150 lines |
| Paragraph/Text | ~15 functions | ~200 lines |
| Window/Scene | ~10 functions | ~150 lines |
| **Total** | **~80 functions** | **~1,150 lines** |

### 5.2 Running Flutter - No Embedder Needed

Since Flutter compiles directly to .NET IL, running it is simple:

```bash
# Compile and run Flutter app - it's just .NET!
irondart compile --flutter lib/main.dart -o myapp.dll
dotnet myapp.dll

# Or self-contained executable
irondart publish --flutter -o myapp.exe
./myapp.exe
```

**Everything compiles from Dart:**

| Component | Source | Implementation |
|-----------|--------|----------------|
| Flutter Material | Dart (external/flutter) | **Compiled** |
| Flutter Cupertino | Dart (external/flutter) | **Compiled** |
| Flutter Widgets | Dart (external/flutter) | **Compiled** |
| Flutter Rendering | Dart (external/flutter) | **Compiled** |
| dart:ui Dart code | Dart (external/flutter) | **Compiled** |
| dart:ui native bindings | C# (~1,000 lines) | SkiaSharp calls |
| dart:core Dart code | Dart (external/dart-sdk) | **Compiled** |
| dart:core native bindings | C# (~500 lines) | Primitive bridges |

### 5.3 Platform Channels

Flutter's platform channel mechanism adapted for .NET:

```dart
// Dart side
const channel = MethodChannel('com.example/native');
final result = await channel.invokeMethod('getBatteryLevel');
```

```csharp
// .NET side
public class BatteryPlugin : IFlutterPlugin
{
    public void OnMethodCall(MethodCall call, IResult result)
    {
        if (call.Method == "getBatteryLevel")
        {
            result.Success(GetBatteryLevel());
        }
    }
}
```

## 6. Development Tools

### 6.1 Command-Line Interface

```bash
# IronDart CLI commands
irondart run app.dart              # Run Dart file
irondart compile app.dart          # Compile to .NET assembly
irondart analyze .                 # Analyze project
irondart format .                  # Format code
irondart pub get                   # Get dependencies
irondart test                      # Run tests
irondart doc                       # Generate documentation

# Flutter commands (via ironflutter)
ironflutter create my_app          # Create new Flutter app
ironflutter run                    # Run Flutter app
ironflutter build windows          # Build for Windows
ironflutter build macos            # Build for macOS
ironflutter build linux            # Build for Linux
```

### 6.2 IDE Integration

#### Visual Studio Integration
- Project templates for IronDart and IronFlutter
- IntelliSense for Dart code
- Debugging support
- Hot reload integration

#### Visual Studio Code Extension
- Dart language support via Language Server Protocol
- Flutter widget inspector
- DevTools integration
- Debugging and hot reload

#### JetBrains Rider Plugin
- Full Dart language support
- Flutter integration
- Debugging and profiling

### 6.3 Package Manager

IronDart includes a pub-compatible package manager:

```yaml
# pubspec.yaml (standard format)
name: my_app
dependencies:
  http: ^1.0.0
  # IronDart-specific packages
  irondart_wpf: ^1.0.0
  
# .NET assembly references
dotnet_references:
  - System.Windows.Forms
  - MyCustomAssembly.dll
```

## 7. Performance Considerations

### 7.1 Compilation Strategies

| Mode | Use Case | Implementation |
|------|----------|----------------|
| JIT | Development | DLR interpretation with adaptive compilation |
| AOT | Production | Full .NET IL generation |
| Mixed | Startup | AOT core + JIT for user code |

### 7.2 Optimization Techniques

1. **Inline Caching**: Cache method lookup results
2. **Type Specialization**: Generate type-specific code paths
3. **Escape Analysis**: Stack allocation for short-lived objects
4. **Ahead-of-Time Compilation**: Pre-compile hot paths

### 7.3 Memory Management

- Leverage .NET's generational GC
- Object pooling for frequently allocated types
- Span<T> and Memory<T> for buffer operations
- Weak references for caches

## 8. Compatibility Matrix

### 8.1 Platform Support

| Platform | Runtime | Status |
|----------|---------|--------|
| Windows x64 | .NET 8.0+ | Primary |
| Windows ARM64 | .NET 8.0+ | Planned |
| macOS x64 | .NET 8.0+ | Primary |
| macOS ARM64 | .NET 8.0+ | Primary |
| Linux x64 | .NET 8.0+ | Primary |
| Linux ARM64 | .NET 8.0+ | Planned |
| iOS | .NET MAUI | Planned |
| Android | .NET MAUI | Planned |

### 8.2 Dart SDK Compatibility

| Library | Implementation | Notes |
|---------|----------------|-------|
| dart:core | **Compiled from Dart** | Primitive bridges only |
| dart:async | **Compiled from Dart** | Scheduler bridge |
| dart:collection | **Compiled from Dart** | Pure Dart, no bridges |
| dart:convert | **Compiled from Dart** | Pure Dart, no bridges |
| dart:io | **Compiled from Dart** | Native I/O bridges |
| dart:math | **Compiled from Dart** | Random seed bridge |
| dart:typed_data | **Compiled from Dart** | Memory backing bridge |
| dart:isolate | **Compiled from Dart** | Thread/channel bridges |
| dart:ui | **Compiled from Dart** | Native bindings to SkiaSharp |
| dart:clr | **C# (IronDart)** | .NET interop layer (new) |
| dart:ffi | P/Invoke mapping | Limited compatibility |
| dart:html | Not applicable | Web only |
| dart:js | Not applicable | Web only |

### 8.3 Flutter Compatibility

| Component | Implementation | Notes |
|-----------|----------------|-------|
| Flutter Framework | **Compiled from Dart** | From external/flutter submodule |
| Material | **Compiled from Dart** | Pure Dart widgets |
| Cupertino | **Compiled from Dart** | Pure Dart widgets |
| Rendering | **Compiled from Dart** | Calls dart:ui |
| Animation | **Compiled from Dart** | Pure Dart |
| Gestures | **Compiled from Dart** | Pure Dart |
| dart:ui | **Compiled from Dart** | Native bindings (~80 functions) |
| Platform Channels | Bridge | .NET integration |

### 8.4 What We Actually Write in C#

```
┌────────────────────────────────────────────────────────────────────────────┐
│                    C# Code in IronDart (~15,000 lines)                      │
├────────────────────────────────────────────────────────────────────────────┤
│                                                                            │
│  1. Kernel Reader (~3,000 lines)                                           │
│     - Binary .dill file parser                                             │
│     - Kernel AST node classes                                              │
│                                                                            │
│  2. IL Backend (~8,000 lines)                                              │
│     - Kernel → .NET IL transformation                                      │
│     - Type mapping                                                         │
│     - Method compilation                                                   │
│                                                                            │
│  3. Native Bridges for SDK (~3,000 lines)                                  │
│     - Primitive operations (int, double, String) ~500 lines                │
│     - File/Socket/Process natives (dart:io) ~1,500 lines                   │
│     - Timer/Scheduler ~300 lines                                           │
│     - Isolate/Channel ~500 lines                                           │
│     - Random, memory backing ~200 lines                                    │
│                                                                            │
│  4. Native Bindings for dart:ui (~1,000 lines)                             │
│     - Canvas, Paint, Path → SkiaSharp calls                                │
│     - ~80 external functions                                               │
│                                                                            │
│  5. dart:clr Interop (~500 lines)                                          │
│     - .NET assembly loading, reflection                                    │
│                                                                            │
└────────────────────────────────────────────────────────────────────────────┘

┌────────────────────────────────────────────────────────────────────────────┐
│           Dart Code We DON'T Rewrite (compiled via IronDart)               │
├────────────────────────────────────────────────────────────────────────────┤
│                                                                            │
│  • Dart SDK: ~300,000 lines (from external/dart-sdk)                       │
│    - dart:core, dart:async, dart:collection, dart:convert, etc.            │
│    - All compiled to .NET IL                                               │
│                                                                            │
│  • Flutter: ~500,000 lines (from external/flutter)                         │
│    - Framework, widgets, material, cupertino, rendering                    │
│    - dart:ui Dart code (Canvas, Paint classes)                             │
│    - All compiled to .NET IL                                               │
│                                                                            │
│  We compile all of this. We don't rewrite any of it.                       │
│                                                                            │
└────────────────────────────────────────────────────────────────────────────┘
```

## 9. Licensing

IronDart is released under the Apache License 2.0, consistent with:
- Dart SDK (BSD 3-Clause)
- Flutter Framework (BSD 3-Clause)
- IronPython (Apache 2.0)

## 10. Versioning

IronDart follows semantic versioning aligned with Dart releases:

```
IronDart 3.x.y corresponds to Dart 3.x compatibility
```

## Appendix A: Glossary

- **CLR**: Common Language Runtime - .NET's execution engine
- **DLR**: Dynamic Language Runtime - Runtime for dynamic languages on .NET
- **IL**: Intermediate Language - .NET's bytecode format
- **AOT**: Ahead-of-Time compilation
- **JIT**: Just-in-Time compilation
- **Isolate**: Dart's concurrency primitive (single-threaded worker)

## Appendix B: References

1. [Dart Language Specification](https://dart.dev/guides/language/spec)
2. [Flutter Architecture](https://docs.flutter.dev/resources/architectural-overview)
3. [IronPython Implementation](https://github.com/IronLanguages/ironpython3)
4. [Dynamic Language Runtime](https://docs.microsoft.com/en-us/dotnet/framework/reflection-and-codedom/dynamic-language-runtime-overview)
5. [.NET Runtime](https://github.com/dotnet/runtime)
