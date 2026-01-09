using System.Text;
using System.Text.Json;

namespace IronDart.Flutter.Channels;

/// <summary>
/// Base class for Flutter platform channels.
/// </summary>
public abstract class PlatformChannel
{
    /// <summary>
    /// Gets the name of this channel.
    /// </summary>
    public string Name { get; }
    
    /// <summary>
    /// Gets the codec used for encoding/decoding messages.
    /// </summary>
    public MessageCodec Codec { get; }
    
    /// <summary>
    /// Creates a new platform channel with the specified name and codec.
    /// </summary>
    protected PlatformChannel(string name, MessageCodec codec)
    {
        Name = name ?? throw new ArgumentNullException(nameof(name));
        Codec = codec ?? throw new ArgumentNullException(nameof(codec));
    }
}

/// <summary>
/// A basic message channel for communication between .NET and Flutter.
/// </summary>
/// <typeparam name="T">The type of messages on this channel.</typeparam>
public sealed class BasicMessageChannel<T> : PlatformChannel
{
    private readonly Func<byte[], byte[]?>? _sendMessage;
    private Action<T?, Action<T?>?>? _messageHandler;
    
    /// <summary>
    /// Creates a new basic message channel.
    /// </summary>
    public BasicMessageChannel(string name, MessageCodec codec, Func<byte[], byte[]?>? sendMessage = null)
        : base(name, codec)
    {
        _sendMessage = sendMessage;
    }
    
    /// <summary>
    /// Sets the message handler for this channel.
    /// </summary>
    public void SetMessageHandler(Action<T?, Action<T?>?>? handler)
    {
        _messageHandler = handler;
    }
    
    /// <summary>
    /// Sends a message on this channel.
    /// </summary>
    public T? Send(T? message)
    {
        if (_sendMessage == null)
            return default;
        
        var encoded = Codec.EncodeMessage(message);
        var responseBytes = _sendMessage(encoded ?? []);
        if (responseBytes == null)
            return default;
        return (T?)(object?)Codec.DecodeMessage<object>(responseBytes);
    }
    
    /// <summary>
    /// Handles an incoming message.
    /// </summary>
    public byte[]? HandleMessage(byte[] message)
    {
        if (_messageHandler == null)
            return null;
        
        var decoded = Codec.DecodeMessage<T>(message);
        T? response = default;
        
        _messageHandler(decoded, r => response = r);
        
        return Codec.EncodeMessage(response);
    }
}

/// <summary>
/// A method channel for invoking methods between .NET and Flutter.
/// </summary>
public sealed class MethodChannel : PlatformChannel
{
    private readonly Func<byte[], byte[]?>? _invokeMethod;
    private readonly Dictionary<string, Func<object?, Task<object?>>> _methodHandlers = new();
    
    /// <summary>
    /// Creates a new method channel.
    /// </summary>
    public MethodChannel(string name, MethodCodec codec, Func<byte[], byte[]?>? invokeMethod = null)
        : base(name, codec)
    {
        _invokeMethod = invokeMethod;
    }
    
    /// <summary>
    /// Registers a method handler.
    /// </summary>
    public void SetMethodCallHandler(string method, Func<object?, Task<object?>> handler)
    {
        _methodHandlers[method] = handler;
    }
    
    /// <summary>
    /// Sets the handler for all method calls on this channel.
    /// </summary>
    public void SetMethodCallHandler(Func<string, object?, Task<object?>> handler)
    {
        // Store as a catch-all handler
        _methodHandlers["*"] = args => 
        {
            if (args is MethodCall call)
                return handler(call.Method, call.Arguments);
            return Task.FromResult<object?>(null);
        };
    }
    
    /// <summary>
    /// Invokes a method on the Flutter side.
    /// </summary>
    public async Task<T?> InvokeMethod<T>(string method, object? arguments = null)
    {
        if (_invokeMethod == null)
            return default;
        
        var methodCodec = (MethodCodec)Codec;
        var encoded = methodCodec.EncodeMethodCall(new MethodCall(method, arguments));
        
        var responseBytes = _invokeMethod(encoded);
        if (responseBytes == null)
            return default;
        
        return methodCodec.DecodeEnvelope<T>(responseBytes);
    }
    
    /// <summary>
    /// Handles an incoming method call.
    /// </summary>
    public async Task<byte[]?> HandleMethodCall(byte[] message)
    {
        var methodCodec = (MethodCodec)Codec;
        var call = methodCodec.DecodeMethodCall(message);
        
        if (_methodHandlers.TryGetValue(call.Method, out var handler))
        {
            try
            {
                var result = await handler(call.Arguments);
                return methodCodec.EncodeSuccessEnvelope(result);
            }
            catch (Exception ex)
            {
                return methodCodec.EncodeErrorEnvelope(ex.GetType().Name, ex.Message, ex.StackTrace);
            }
        }
        else if (_methodHandlers.TryGetValue("*", out var catchAllHandler))
        {
            try
            {
                var result = await catchAllHandler(call);
                return methodCodec.EncodeSuccessEnvelope(result);
            }
            catch (Exception ex)
            {
                return methodCodec.EncodeErrorEnvelope(ex.GetType().Name, ex.Message, ex.StackTrace);
            }
        }
        
        return methodCodec.EncodeErrorEnvelope(
            "MissingPluginException",
            $"No implementation found for method {call.Method} on channel {Name}",
            null);
    }
}

/// <summary>
/// Represents a method call.
/// </summary>
public record MethodCall(string Method, object? Arguments);

/// <summary>
/// An event channel for streams between .NET and Flutter.
/// </summary>
public sealed class EventChannel : PlatformChannel
{
    private readonly Func<byte[], byte[]?>? _sendEvent;
    private Func<object?, IAsyncEnumerable<object?>>? _streamHandler;
    
    /// <summary>
    /// Creates a new event channel.
    /// </summary>
    public EventChannel(string name, MethodCodec codec, Func<byte[], byte[]?>? sendEvent = null)
        : base(name, codec)
    {
        _sendEvent = sendEvent;
    }
    
    /// <summary>
    /// Sets the stream handler for this channel.
    /// </summary>
    public void SetStreamHandler(Func<object?, IAsyncEnumerable<object?>> handler)
    {
        _streamHandler = handler;
    }
    
    /// <summary>
    /// Handles a listen request.
    /// </summary>
    public async Task HandleListen(object? arguments, Action<object?> onEvent, Action<object?> onError, Action onDone)
    {
        if (_streamHandler == null)
        {
            onDone();
            return;
        }
        
        try
        {
            await foreach (var item in _streamHandler(arguments))
            {
                onEvent(item);
            }
            onDone();
        }
        catch (Exception ex)
        {
            onError(new { code = ex.GetType().Name, message = ex.Message });
        }
    }
}
