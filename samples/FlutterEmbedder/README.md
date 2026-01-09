# Flutter Embedder Sample

This sample demonstrates how to embed a Flutter application in a .NET application using IronDart.Flutter.

## Prerequisites

1. **Flutter SDK** - Install from https://flutter.dev
2. **Flutter Engine Library** - Copy the appropriate library to your output directory:
   - Windows: `flutter_engine.dll`
   - Linux: `libflutter_engine.so`
   - macOS: `libflutter_engine.dylib`
3. **ICU Data** - Copy `icudtl.dat` from Flutter SDK to your output directory

## Building a Flutter App

First, create and build a Flutter app:

```bash
# Create a new Flutter app
flutter create my_app
cd my_app

# Build the asset bundle (debug mode)
flutter build bundle

# For release mode (requires AOT compilation)
flutter build bundle --release
```

The built assets will be in `build/flutter_assets/`.

## Getting Flutter Engine Library

The Flutter engine library can be found in your Flutter SDK cache:

```bash
# Find the engine library
find $FLUTTER_ROOT/bin/cache/artifacts/engine -name "flutter_engine*"

# Typical locations:
# Windows: flutter/bin/cache/artifacts/engine/windows-x64/flutter_engine.dll
# Linux: flutter/bin/cache/artifacts/engine/linux-x64/libflutter_engine.so
# macOS: flutter/bin/cache/artifacts/engine/darwin-x64/libflutter_engine.dylib
```

Copy the library and `icudtl.dat` to your working directory.

## Running the Sample

```bash
# Build the sample
dotnet build

# Run with paths to your Flutter app
dotnet run -- /path/to/flutter_assets /path/to/icudtl.dat

# With AOT snapshot (release mode)
dotnet run -- /path/to/flutter_assets /path/to/icudtl.dat /path/to/app.so
```

## Example

```bash
# Create a test Flutter app
cd /tmp
flutter create hello_flutter
cd hello_flutter
flutter build bundle

# Run with IronDart embedder
cd /path/to/IronDart/samples/FlutterEmbedder
dotnet run -- /tmp/hello_flutter/build/flutter_assets /path/to/icudtl.dat
```

## Architecture

```
┌─────────────────────────────────────────────────────┐
│                  .NET Application                    │
├─────────────────────────────────────────────────────┤
│  FlutterWindow (Platform-specific)                  │
│  ├─ Win32FlutterWindow (Windows)                    │
│  ├─ GtkFlutterWindow (Linux)                        │
│  └─ CocoaFlutterWindow (macOS)                      │
├─────────────────────────────────────────────────────┤
│  FlutterEmbedder                                    │
│  ├─ Engine lifecycle management                     │
│  ├─ Input event forwarding                          │
│  └─ Platform channel support                        │
├─────────────────────────────────────────────────────┤
│  FlutterEngineApi (P/Invoke)                        │
│  └─ flutter_engine native library                   │
├─────────────────────────────────────────────────────┤
│  Flutter Engine (Native)                            │
│  ├─ Dart VM                                         │
│  ├─ Skia/Impeller rendering                         │
│  └─ Flutter framework                               │
└─────────────────────────────────────────────────────┘
```

## Platform Channels

The embedder supports Flutter platform channels for communication:

```csharp
// Create a method channel
var channel = new MethodChannel("my.channel", StandardMethodCodec.Instance);

// Handle method calls from Flutter
channel.SetMethodCallHandler(async (method, args) =>
{
    if (method == "getBatteryLevel")
    {
        return 100; // Return battery level
    }
    throw new NotImplementedException($"Method {method} not implemented");
});

// Call methods in Flutter
var result = await channel.InvokeMethod<string>("flutterMethod", new { arg1 = "value" });
```

## Troubleshooting

### DllNotFoundException
Make sure `flutter_engine.dll` (or equivalent) is in your PATH or application directory.

### InvalidOperationException on Run()
- Check that assets path points to a valid `flutter_assets` directory
- Verify ICU data file exists and is readable
- Ensure Flutter app was built correctly

### Black screen / No rendering
- Verify OpenGL is available on your system
- Try setting `UseSoftwareRenderer = true` in options
- Check console for Flutter engine errors
