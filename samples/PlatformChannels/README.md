# Platform Channels Sample

This sample demonstrates Flutter platform channel codecs and message handling without requiring a running Flutter engine.

## Overview

Flutter platform channels are the mechanism for communication between Dart/Flutter code and native platform code. This sample shows how the .NET implementations of these channels work.

## Running the Sample

```bash
dotnet run
```

## Output

The sample demonstrates:

1. **Binary Codec** - Raw byte array encoding
2. **String Codec** - UTF-8 string encoding
3. **JSON Codec** - JSON message and method encoding
4. **Standard Codec** - Flutter's binary protocol codec
5. **Basic Message Channel** - Simple message passing
6. **Method Channel** - RPC-style method invocation

## Codecs

### Binary Codec
Passes binary data through unchanged. Useful for raw data transfer.

```csharp
var codec = BinaryCodec.Instance;
var encoded = codec.EncodeMessage(new byte[] { 1, 2, 3 });
```

### String Codec
Encodes strings as UTF-8 bytes.

```csharp
var codec = StringCodec.Instance;
var encoded = codec.EncodeMessage("Hello, Flutter!");
```

### JSON Message Codec
Encodes objects as JSON.

```csharp
var codec = JsonMessageCodec.Instance;
var encoded = codec.EncodeMessage(new { name = "test", value = 42 });
```

### JSON Method Codec
Encodes method calls and responses as JSON.

```csharp
var codec = JsonMethodCodec.Instance;
var call = codec.EncodeMethodCall(new MethodCall("getName", null));
var success = codec.EncodeSuccessEnvelope("result");
var error = codec.EncodeErrorEnvelope("CODE", "message", null);
```

### Standard Message Codec
Flutter's efficient binary encoding format.

```csharp
var codec = StandardMessageCodec.Instance;
var encoded = codec.EncodeMessage(new List<object?> { 1, "two", 3.0, null });
```

### Standard Method Codec
Method calls using Standard Message Codec format.

```csharp
var codec = StandardMethodCodec.Instance;
var call = codec.EncodeMethodCall(new MethodCall("method", args));
```

## Channels

### Basic Message Channel
For simple message passing with automatic encoding/decoding.

```csharp
var channel = new BasicMessageChannel<string>("my.channel", StringCodec.Instance);

channel.SetMessageHandler((message, reply) =>
{
    Console.WriteLine($"Received: {message}");
    reply?.Invoke($"Response to: {message}");
});
```

### Method Channel
For RPC-style method invocation.

```csharp
var channel = new MethodChannel("my.methods", JsonMethodCodec.Instance);

// Handle specific method
channel.SetMethodCallHandler("getVersion", async (args) =>
{
    return "1.0.0";
});

// Handle all methods (catch-all)
channel.SetMethodCallHandler(async (method, args) =>
{
    return $"Called {method}";
});

// Call a method (when connected to Flutter)
var result = await channel.InvokeMethod<string>("flutterMethod", args);
```

### Event Channel
For streaming data from native to Flutter.

```csharp
var channel = new EventChannel("my.events", JsonMethodCodec.Instance);

channel.SetStreamHandler(async IAsyncEnumerable<object?> (args) =>
{
    for (int i = 0; i < 10; i++)
    {
        yield return new { count = i };
        await Task.Delay(1000);
    }
});
```

## Standard Codec Type Markers

The Standard Message Codec uses these type markers:

| Marker | Type |
|--------|------|
| 0 | null |
| 1 | true |
| 2 | false |
| 3 | int32 |
| 4 | int64 |
| 6 | float64 |
| 7 | string |
| 8 | Uint8List |
| 9 | Int32List |
| 10 | Int64List |
| 11 | Float64List |
| 12 | List |
| 13 | Map |

## Integration with Flutter

In your Flutter app, use matching channels:

```dart
// Dart side
import 'package:flutter/services.dart';

final channel = MethodChannel('my.methods');

// Call .NET method
final version = await channel.invokeMethod<String>('getVersion');

// Handle .NET method calls
channel.setMethodCallHandler((call) async {
  if (call.method == 'updateUI') {
    // Handle the call
    return 'done';
  }
  throw MissingPluginException();
});
```
