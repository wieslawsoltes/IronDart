# IronDart Samples

This directory contains sample applications demonstrating IronDart capabilities.

## Samples

### [HelloDart](HelloDart/)

Basic sample showing how to host and execute Dart code from .NET.

**Features:**
- Variable sharing between .NET and Dart
- Scope-based execution
- Dynamic object access
- Pre-compiled kernel loading

```bash
cd HelloDart
dotnet run
```

### [DartCompiler](DartCompiler/)

Demonstrates compiling and executing actual `.dart` source files.

**Features:**
- Dart SDK integration
- Multiple Dart source files showcasing language features
- Interactive file selection
- Source code display before execution

**Included Dart Files:**
- `hello.dart` - Basic program structure
- `calculator.dart` - Classes and method chaining
- `person.dart` - Constructors, inheritance, factories
- `async_demo.dart` - Async/await, Futures, Streams
- `collections.dart` - List, Map, Set operations

```bash
cd DartCompiler
dotnet run              # Interactive menu
dotnet run -- hello     # Run specific file
```

### [PlatformChannels](PlatformChannels/)

Demonstrates Flutter platform channel codecs and message handling.

**Features:**
- Binary, String, JSON, and Standard codecs
- Basic message channels
- Method channels with handlers
- Event channels for streaming

```bash
cd PlatformChannels
dotnet run
```

### [FlutterEmbedder](FlutterEmbedder/)

Shows how to embed a Flutter application in a .NET host using the Flutter engine.

**Features:**
- Flutter engine integration via P/Invoke
- Window management (Win32, GTK, Cocoa)
- Input event forwarding
- Platform channel communication

```bash
cd FlutterEmbedder
dotnet run -- /path/to/flutter_assets /path/to/icudtl.dat
```

## Building All Samples

From the repository root:

```bash
dotnet build
```

## Prerequisites

- .NET 8.0 SDK
- For DartCompiler: Dart SDK (install from https://dart.dev/get-dart)
- For FlutterEmbedder: Flutter SDK and flutter_engine native library

## Sample Structure

```
samples/
├── HelloDart/           # Basic Dart hosting
│   ├── Program.cs
│   ├── HelloDart.csproj
│   └── README.md
├── DartCompiler/        # Dart source compilation
│   ├── Program.cs
│   ├── DartCompiler.csproj
│   ├── README.md
│   └── dart/
│       ├── hello.dart
│       ├── calculator.dart
│       ├── person.dart
│       ├── async_demo.dart
│       └── collections.dart
├── PlatformChannels/    # Flutter platform channels
│   ├── Program.cs
│   ├── PlatformChannels.csproj
│   └── README.md
├── FlutterEmbedder/     # Flutter engine embedding
│   ├── Program.cs
│   ├── FlutterEmbedder.csproj
│   └── README.md
└── README.md           # This file
```

## Creating Your Own Application

### Dart Scripting

```csharp
using IronDart.Hosting;

using var engine = new DartEngine();
var result = engine.Evaluate("'Hello, ' + 'World!'");
Console.WriteLine(result); // Hello, World!
```

### Flutter Embedding

```csharp
using IronDart.Flutter.Embedder;

var options = new FlutterEmbedderOptions
{
    AssetsPath = "./flutter_assets",
    IcuDataPath = "./icudtl.dat",
};

using var embedder = new FlutterEmbedder(options);
embedder.Run();
// ... handle window events ...
embedder.Shutdown();
```

### Platform Channels

```csharp
using IronDart.Flutter.Channels;

var channel = new MethodChannel("my.channel", StandardMethodCodec.Instance);

channel.SetMethodCallHandler(async (method, args) =>
{
    return method switch
    {
        "getVersion" => "1.0.0",
        "getData" => new { name = "test", value = 42 },
        _ => throw new NotImplementedException()
    };
});
```
