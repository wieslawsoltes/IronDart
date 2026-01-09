# IronDart - Dart on .NET

## Build Status

[![Build](https://github.com/user/IronDart/actions/workflows/ci.yml/badge.svg)](https://github.com/user/IronDart/actions/workflows/ci.yml)
[![NuGet](https://img.shields.io/nuget/v/IronDart.svg)](https://www.nuget.org/packages/IronDart/)
[![License](https://img.shields.io/badge/license-Apache%202.0-blue.svg)](LICENSE)

IronDart is a comprehensive implementation of the Dart programming language running on the .NET Common Language Runtime (CLR). It brings Dart's powerful language features and Flutter's cross-platform UI framework to the .NET ecosystem.

## Quick Start

```bash
# Clone with submodules
git clone --recursive https://github.com/user/IronDart.git
cd IronDart

# Build
dotnet build

# Run a Dart program
dotnet run --project src/IronDart.Tools -- run samples/hello.dart
```

## Features

- **Full Dart 3.x Language Support** - Reuses Dart SDK's Common Front-End (CFE)
- **Flutter Support** - Run Flutter apps on .NET
- **.NET Interoperability** - Seamlessly call .NET from Dart and vice versa
- **Cross-Platform** - Windows, macOS, Linux support

## Architecture

IronDart compiles Dart code to .NET IL via the Dart Kernel intermediate representation:

```
Dart Source → CFE → Kernel (.dill) → IronDart Backend → .NET IL → CLR
```

This approach guarantees 100% language compatibility and minimal maintenance burden.

## Project Structure

```
IronDart/
├── external/                       # Git submodules
│   ├── dart-sdk/                   # Dart SDK
│   └── flutter/                    # Flutter SDK
├── src/
│   ├── IronDart.Kernel/           # Kernel binary reader
│   ├── IronDart.Backend/          # Kernel-to-IL compiler
│   ├── IronDart.Runtime/          # Native bridges (thin layer)
│   ├── IronDart.Hosting/          # Embedding API
│   └── IronDart.Tools/            # CLI tools
├── tests/
├── samples/
└── docs/
```

## Building from Source

### Prerequisites

- .NET 8.0 SDK or later
- Git (with submodule support)
- Dart SDK (for CFE - bundled in submodule)

### Build Steps

```bash
# Clone repository with submodules
git clone --recursive https://github.com/user/IronDart.git
cd IronDart

# Initialize submodules if needed
git submodule update --init --recursive

# Build all projects
dotnet build

# Run tests
dotnet test

# Create NuGet packages
dotnet pack -c Release
```

## Usage

### Running Dart Code

```bash
# Run a Dart file
irondart run myprogram.dart

# Compile to .NET assembly
irondart compile myprogram.dart -o myprogram.dll

# Run compiled assembly
dotnet myprogram.dll
```

### Embedding in .NET Applications

```csharp
using IronDart.Hosting;

// Create Dart runtime
using var runtime = new DartRuntime();

// Execute Dart code
var result = runtime.Execute(@"
    void main() {
        print('Hello from Dart!');
    }
");

// Call Dart functions from C#
var dartFunction = runtime.GetFunction("myFunction");
var output = dartFunction.Call(arg1, arg2);
```

### .NET Interop from Dart

```dart
import 'dart:clr';

void main() {
  // Load .NET assembly
  Clr.addReference('System.Net.Http');
  
  // Create .NET objects
  final httpClient = ClrType.of('System.Net.Http', 'HttpClient')();
  
  // Call .NET methods
  final response = await httpClient.GetStringAsync('https://example.com');
  print(response);
}
```

## Documentation

- [Specification](SPECIFICATION.md) - Technical specification
- [Implementation Plan](IMPLEMENTATION_PLAN.md) - Development roadmap
- [API Documentation](docs/api/index.md) - API reference
- [Contributing](CONTRIBUTING.md) - How to contribute

## Contributing

We welcome contributions! Please read our [Contributing Guidelines](CONTRIBUTING.md) before submitting a pull request.

### Areas Needing Help

- Native bridges for dart:io, dart:isolate
- dart:ui SkiaSharp bindings
- Test suite execution
- Documentation
- Performance optimization

## License

Apache License 2.0 - see [LICENSE](LICENSE) for details.

## Acknowledgments

- [Dart Team](https://dart.dev) - For the excellent Dart SDK and CFE
- [Flutter Team](https://flutter.dev) - For the Flutter framework
- [IronPython](https://ironpython.net) - Inspiration for the IronDart approach
- [SkiaSharp](https://github.com/mono/SkiaSharp) - .NET Skia bindings

## Contact

- GitHub Issues: https://github.com/user/IronDart/issues
- Discussions: https://github.com/user/IronDart/discussions
