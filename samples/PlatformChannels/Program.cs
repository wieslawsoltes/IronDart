using IronDart.Flutter.Channels;

namespace PlatformChannelsSample;

/// <summary>
/// Sample demonstrating Flutter platform channel codecs and message handling.
/// This sample shows how the channel infrastructure works without requiring
/// a running Flutter engine.
/// </summary>
public class Program
{
    public static async Task Main(string[] args)
    {
        Console.WriteLine("Platform Channels Sample");
        Console.WriteLine("========================");
        Console.WriteLine();

        // Demonstrate different codecs
        DemonstrateBinaryCodec();
        DemonstrateStringCodec();
        DemonstrateJsonCodec();
        DemonstrateStandardCodec();

        // Demonstrate channels
        DemonstrateBasicMessageChannel();
        await DemonstrateMethodChannel();

        Console.WriteLine();
        Console.WriteLine("All samples completed successfully!");
    }

    private static void DemonstrateBinaryCodec()
    {
        Console.WriteLine("Binary Codec");
        Console.WriteLine("------------");

        var codec = BinaryCodec.Instance;
        var data = new byte[] { 0x48, 0x65, 0x6c, 0x6c, 0x6f }; // "Hello" in ASCII

        var encoded = codec.EncodeMessage(data);
        var decoded = codec.DecodeMessage<byte[]>(encoded!);

        Console.WriteLine($"  Original: [{string.Join(", ", data)}]");
        Console.WriteLine($"  Encoded:  [{string.Join(", ", encoded!)}]");
        Console.WriteLine($"  Decoded:  [{string.Join(", ", decoded!)}]");
        Console.WriteLine();
    }

    private static void DemonstrateStringCodec()
    {
        Console.WriteLine("String Codec");
        Console.WriteLine("------------");

        var codec = StringCodec.Instance;
        var message = "Hello, Flutter! 🚀";

        var encoded = codec.EncodeMessage(message);
        var decoded = codec.DecodeMessage<string>(encoded!);

        Console.WriteLine($"  Original: {message}");
        Console.WriteLine($"  Encoded:  {encoded!.Length} bytes");
        Console.WriteLine($"  Decoded:  {decoded}");
        Console.WriteLine();
    }

    private static void DemonstrateJsonCodec()
    {
        Console.WriteLine("JSON Codec");
        Console.WriteLine("----------");

        var codec = JsonMessageCodec.Instance;
        var message = new
        {
            type = "greeting",
            content = "Hello from .NET",
            timestamp = DateTime.UtcNow.ToString("O"),
            values = new[] { 1, 2, 3 }
        };

        var encoded = codec.EncodeMessage(message);
        var json = System.Text.Encoding.UTF8.GetString(encoded!);

        Console.WriteLine($"  Original: {{ type={message.type}, content={message.content}, ... }}");
        Console.WriteLine($"  Encoded:  {json}");
        Console.WriteLine();

        // Method codec
        Console.WriteLine("JSON Method Codec");
        Console.WriteLine("-----------------");

        var methodCodec = JsonMethodCodec.Instance;
        var call = new MethodCall("getPlatformVersion", new { platform = "dotnet" });

        var callEncoded = methodCodec.EncodeMethodCall(call);
        var callJson = System.Text.Encoding.UTF8.GetString(callEncoded);

        Console.WriteLine($"  Method:   {call.Method}");
        Console.WriteLine($"  Encoded:  {callJson}");

        var successEnvelope = methodCodec.EncodeSuccessEnvelope(".NET 8.0");
        var successJson = System.Text.Encoding.UTF8.GetString(successEnvelope);
        Console.WriteLine($"  Success:  {successJson}");

        var errorEnvelope = methodCodec.EncodeErrorEnvelope("UNAVAILABLE", "Feature not available", null);
        var errorJson = System.Text.Encoding.UTF8.GetString(errorEnvelope);
        Console.WriteLine($"  Error:    {errorJson}");
        Console.WriteLine();
    }

    private static void DemonstrateStandardCodec()
    {
        Console.WriteLine("Standard Message Codec");
        Console.WriteLine("----------------------");

        var codec = StandardMessageCodec.Instance;

        // Encode various types
        var nullEncoded = codec.EncodeMessage<object?>(null);
        var boolEncoded = codec.EncodeMessage(true);
        var intEncoded = codec.EncodeMessage(42);
        var stringEncoded = codec.EncodeMessage("Hello");

        Console.WriteLine($"  null:    {BytesToHex(nullEncoded!)}");
        Console.WriteLine($"  true:    {BytesToHex(boolEncoded!)}");
        Console.WriteLine($"  42:      {BytesToHex(intEncoded!)}");
        Console.WriteLine($"  'Hello': {BytesToHex(stringEncoded!)}");
        Console.WriteLine();

        Console.WriteLine("Standard Method Codec");
        Console.WriteLine("---------------------");

        var methodCodec = StandardMethodCodec.Instance;
        var call = new MethodCall("test", null);

        var callEncoded = methodCodec.EncodeMethodCall(call);
        Console.WriteLine($"  Call:    {BytesToHex(callEncoded)}");

        var successEncoded = methodCodec.EncodeSuccessEnvelope("result");
        Console.WriteLine($"  Success: {BytesToHex(successEncoded)}");

        var errorEncoded = methodCodec.EncodeErrorEnvelope("ERROR", "msg", null);
        Console.WriteLine($"  Error:   {BytesToHex(errorEncoded)}");
        Console.WriteLine();
    }

    private static void DemonstrateBasicMessageChannel()
    {
        Console.WriteLine("Basic Message Channel");
        Console.WriteLine("---------------------");

        var channel = new BasicMessageChannel<string>("demo.messages", StringCodec.Instance);

        // Set up message handler
        string? lastMessage = null;
        channel.SetMessageHandler((message, reply) =>
        {
            Console.WriteLine($"  Received: {message}");
            lastMessage = message;
            reply?.Invoke($"Echo: {message}");
        });

        // Simulate receiving a message
        var incomingMessage = System.Text.Encoding.UTF8.GetBytes("Hello from Flutter!");
        var response = channel.HandleMessage(incomingMessage);

        if (response != null)
        {
            var responseText = System.Text.Encoding.UTF8.GetString(response);
            Console.WriteLine($"  Response: {responseText}");
        }

        Console.WriteLine();
    }

    private static async Task DemonstrateMethodChannel()
    {
        Console.WriteLine("Method Channel");
        Console.WriteLine("--------------");

        var channel = new MethodChannel("demo.methods", JsonMethodCodec.Instance);

        // Register method handlers
        channel.SetMethodCallHandler("add", async (args) =>
        {
            // In real usage, args would be deserialized properly
            Console.WriteLine($"  add() called with: {args}");
            return 42; // Simulated result
        });

        channel.SetMethodCallHandler("greet", async (args) =>
        {
            Console.WriteLine($"  greet() called");
            return "Hello from .NET!";
        });

        // Simulate incoming method calls
        Console.WriteLine("  Simulating method calls...");

        var addCall = JsonMethodCodec.Instance.EncodeMethodCall(
            new MethodCall("add", new { a = 5, b = 3 }));
        var addResponse = await channel.HandleMethodCall(addCall);
        Console.WriteLine($"  add response: {System.Text.Encoding.UTF8.GetString(addResponse!)}");

        var greetCall = JsonMethodCodec.Instance.EncodeMethodCall(
            new MethodCall("greet", null));
        var greetResponse = await channel.HandleMethodCall(greetCall);
        Console.WriteLine($"  greet response: {System.Text.Encoding.UTF8.GetString(greetResponse!)}");

        // Demonstrate unknown method handling
        var unknownCall = JsonMethodCodec.Instance.EncodeMethodCall(
            new MethodCall("unknownMethod", null));
        var unknownResponse = await channel.HandleMethodCall(unknownCall);
        Console.WriteLine($"  unknown response: {System.Text.Encoding.UTF8.GetString(unknownResponse!)}");

        Console.WriteLine();
    }

    private static string BytesToHex(byte[] bytes)
    {
        return "[" + string.Join(" ", bytes.Select(b => b.ToString("X2"))) + "]";
    }
}
