using System.Text;
using System.Text.Json;

namespace IronDart.Flutter.Channels;

/// <summary>
/// Base class for message codecs.
/// </summary>
public abstract class MessageCodec
{
    /// <summary>
    /// Encodes a message to bytes.
    /// </summary>
    public abstract byte[]? EncodeMessage<T>(T? message);
    
    /// <summary>
    /// Decodes a message from bytes.
    /// </summary>
    public abstract T? DecodeMessage<T>(byte[] message);
}

/// <summary>
/// Base class for method codecs.
/// </summary>
public abstract class MethodCodec : MessageCodec
{
    /// <summary>
    /// Encodes a method call to bytes.
    /// </summary>
    public abstract byte[] EncodeMethodCall(MethodCall call);
    
    /// <summary>
    /// Decodes a method call from bytes.
    /// </summary>
    public abstract MethodCall DecodeMethodCall(byte[] message);
    
    /// <summary>
    /// Encodes a successful response envelope.
    /// </summary>
    public abstract byte[] EncodeSuccessEnvelope(object? result);
    
    /// <summary>
    /// Encodes an error response envelope.
    /// </summary>
    public abstract byte[] EncodeErrorEnvelope(string code, string? message, object? details);
    
    /// <summary>
    /// Decodes a response envelope.
    /// </summary>
    public abstract T? DecodeEnvelope<T>(byte[] envelope);
}

/// <summary>
/// A codec that passes binary data through unchanged.
/// </summary>
public sealed class BinaryCodec : MessageCodec
{
    /// <summary>
    /// Singleton instance.
    /// </summary>
    public static readonly BinaryCodec Instance = new();
    
    private BinaryCodec() { }
    
    /// <inheritdoc />
    public override byte[]? EncodeMessage<T>(T? message) where T : default
    {
        if (message is byte[] bytes)
            return bytes;
        return null;
    }
    
    /// <inheritdoc />
    public override T? DecodeMessage<T>(byte[] message) where T : default
    {
        if (typeof(T) == typeof(byte[]))
            return (T)(object)message;
        return default;
    }
}

/// <summary>
/// A codec that encodes strings as UTF-8.
/// </summary>
public sealed class StringCodec : MessageCodec
{
    /// <summary>
    /// Singleton instance.
    /// </summary>
    public static readonly StringCodec Instance = new();
    
    private StringCodec() { }
    
    /// <inheritdoc />
    public override byte[]? EncodeMessage<T>(T? message) where T : default
    {
        if (message is string str)
            return Encoding.UTF8.GetBytes(str);
        return null;
    }
    
    /// <inheritdoc />
    public override T? DecodeMessage<T>(byte[] message) where T : default
    {
        if (typeof(T) == typeof(string))
            return (T)(object)Encoding.UTF8.GetString(message);
        return default;
    }
}

/// <summary>
/// A codec that uses JSON for encoding/decoding.
/// </summary>
public sealed class JsonMessageCodec : MessageCodec
{
    /// <summary>
    /// Singleton instance.
    /// </summary>
    public static readonly JsonMessageCodec Instance = new();
    
    private static readonly JsonSerializerOptions _options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false,
    };
    
    private JsonMessageCodec() { }
    
    /// <inheritdoc />
    public override byte[]? EncodeMessage<T>(T? message) where T : default
    {
        if (message == null)
            return null;
        return JsonSerializer.SerializeToUtf8Bytes(message, _options);
    }
    
    /// <inheritdoc />
    public override T? DecodeMessage<T>(byte[] message) where T : default
    {
        return JsonSerializer.Deserialize<T>(message, _options);
    }
}

/// <summary>
/// A method codec that uses JSON for encoding/decoding.
/// </summary>
public sealed class JsonMethodCodec : MethodCodec
{
    /// <summary>
    /// Singleton instance.
    /// </summary>
    public static readonly JsonMethodCodec Instance = new();
    
    private static readonly JsonSerializerOptions _options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false,
    };
    
    private JsonMethodCodec() { }
    
    /// <inheritdoc />
    public override byte[]? EncodeMessage<T>(T? message) where T : default
    {
        if (message == null)
            return null;
        return JsonSerializer.SerializeToUtf8Bytes(message, _options);
    }
    
    /// <inheritdoc />
    public override T? DecodeMessage<T>(byte[] message) where T : default
    {
        return JsonSerializer.Deserialize<T>(message, _options);
    }
    
    /// <inheritdoc />
    public override byte[] EncodeMethodCall(MethodCall call)
    {
        var obj = new { method = call.Method, args = call.Arguments };
        return JsonSerializer.SerializeToUtf8Bytes(obj, _options);
    }
    
    /// <inheritdoc />
    public override MethodCall DecodeMethodCall(byte[] message)
    {
        using var doc = JsonDocument.Parse(message);
        var root = doc.RootElement;
        var method = root.GetProperty("method").GetString() ?? "";
        object? args = null;
        
        if (root.TryGetProperty("args", out var argsElement))
        {
            args = JsonSerializer.Deserialize<object>(argsElement.GetRawText(), _options);
        }
        
        return new MethodCall(method, args);
    }
    
    /// <inheritdoc />
    public override byte[] EncodeSuccessEnvelope(object? result)
    {
        var envelope = new object?[] { result };
        return JsonSerializer.SerializeToUtf8Bytes(envelope, _options);
    }
    
    /// <inheritdoc />
    public override byte[] EncodeErrorEnvelope(string code, string? message, object? details)
    {
        var envelope = new object?[] { code, message, details };
        return JsonSerializer.SerializeToUtf8Bytes(envelope, _options);
    }
    
    /// <inheritdoc />
    public override T? DecodeEnvelope<T>(byte[] envelope) where T : default
    {
        using var doc = JsonDocument.Parse(envelope);
        var root = doc.RootElement;
        
        if (root.ValueKind == JsonValueKind.Array && root.GetArrayLength() >= 1)
        {
            var first = root[0];
            // Check if this is an error (3 elements: code, message, details)
            if (root.GetArrayLength() == 3 && first.ValueKind == JsonValueKind.String)
            {
                var code = first.GetString();
                var msg = root[1].GetString();
                throw new PlatformException(code ?? "Unknown", msg);
            }
            
            // Success envelope
            return JsonSerializer.Deserialize<T>(first.GetRawText(), _options);
        }
        
        return default;
    }
}

/// <summary>
/// Standard message codec matching Flutter's StandardMessageCodec.
/// Uses a binary format for efficient encoding.
/// </summary>
public sealed class StandardMessageCodec : MessageCodec
{
    /// <summary>
    /// Singleton instance.
    /// </summary>
    public static readonly StandardMessageCodec Instance = new();
    
    private StandardMessageCodec() { }
    
    private const byte NullValue = 0;
    private const byte TrueValue = 1;
    private const byte FalseValue = 2;
    private const byte Int32Value = 3;
    private const byte Int64Value = 4;
    private const byte Float64Value = 6;
    private const byte StringValue = 7;
    private const byte Uint8ListValue = 8;
    private const byte Int32ListValue = 9;
    private const byte Int64ListValue = 10;
    private const byte Float64ListValue = 11;
    private const byte ListValue = 12;
    private const byte MapValue = 13;
    
    /// <inheritdoc />
    public override byte[]? EncodeMessage<T>(T? message) where T : default
    {
        if (message == null)
            return [NullValue];
        
        using var stream = new MemoryStream();
        WriteValue(stream, message);
        return stream.ToArray();
    }
    
    /// <inheritdoc />
    public override T? DecodeMessage<T>(byte[] message) where T : default
    {
        using var stream = new MemoryStream(message);
        var value = ReadValue(stream);
        return (T?)value;
    }
    
    private void WriteValue(Stream stream, object? value)
    {
        switch (value)
        {
            case null:
                stream.WriteByte(NullValue);
                break;
            case bool b:
                stream.WriteByte(b ? TrueValue : FalseValue);
                break;
            case int i:
                stream.WriteByte(Int32Value);
                WriteInt32(stream, i);
                break;
            case long l:
                stream.WriteByte(Int64Value);
                WriteInt64(stream, l);
                break;
            case double d:
                stream.WriteByte(Float64Value);
                WriteFloat64(stream, d);
                break;
            case string s:
                stream.WriteByte(StringValue);
                WriteString(stream, s);
                break;
            case byte[] bytes:
                stream.WriteByte(Uint8ListValue);
                WriteSize(stream, bytes.Length);
                stream.Write(bytes);
                break;
            case IList<object?> list:
                stream.WriteByte(ListValue);
                WriteSize(stream, list.Count);
                foreach (var item in list)
                    WriteValue(stream, item);
                break;
            case IDictionary<object, object?> dict:
                stream.WriteByte(MapValue);
                WriteSize(stream, dict.Count);
                foreach (var kvp in dict)
                {
                    WriteValue(stream, kvp.Key);
                    WriteValue(stream, kvp.Value);
                }
                break;
            default:
                // Fallback to string representation
                stream.WriteByte(StringValue);
                WriteString(stream, value.ToString() ?? "");
                break;
        }
    }
    
    private object? ReadValue(Stream stream)
    {
        var type = stream.ReadByte();
        return type switch
        {
            NullValue => null,
            TrueValue => true,
            FalseValue => false,
            Int32Value => ReadInt32(stream),
            Int64Value => ReadInt64(stream),
            Float64Value => ReadFloat64(stream),
            StringValue => ReadString(stream),
            Uint8ListValue => ReadUint8List(stream),
            Int32ListValue => ReadInt32List(stream),
            Int64ListValue => ReadInt64List(stream),
            Float64ListValue => ReadFloat64List(stream),
            ListValue => ReadList(stream),
            MapValue => ReadMap(stream),
            _ => throw new InvalidDataException($"Unknown value type: {type}"),
        };
    }
    
    private void WriteSize(Stream stream, int size)
    {
        if (size < 254)
        {
            stream.WriteByte((byte)size);
        }
        else if (size <= 0xFFFF)
        {
            stream.WriteByte(254);
            stream.WriteByte((byte)(size & 0xFF));
            stream.WriteByte((byte)((size >> 8) & 0xFF));
        }
        else
        {
            stream.WriteByte(255);
            WriteInt32(stream, size);
        }
    }
    
    private int ReadSize(Stream stream)
    {
        var first = stream.ReadByte();
        if (first < 254)
            return first;
        if (first == 254)
            return stream.ReadByte() | (stream.ReadByte() << 8);
        return ReadInt32(stream);
    }
    
    private void WriteInt32(Stream stream, int value)
    {
        stream.WriteByte((byte)(value & 0xFF));
        stream.WriteByte((byte)((value >> 8) & 0xFF));
        stream.WriteByte((byte)((value >> 16) & 0xFF));
        stream.WriteByte((byte)((value >> 24) & 0xFF));
    }
    
    private int ReadInt32(Stream stream)
    {
        return stream.ReadByte() 
             | (stream.ReadByte() << 8) 
             | (stream.ReadByte() << 16) 
             | (stream.ReadByte() << 24);
    }
    
    private void WriteInt64(Stream stream, long value)
    {
        for (int i = 0; i < 8; i++)
        {
            stream.WriteByte((byte)(value & 0xFF));
            value >>= 8;
        }
    }
    
    private long ReadInt64(Stream stream)
    {
        long value = 0;
        for (int i = 0; i < 8; i++)
        {
            value |= (long)stream.ReadByte() << (i * 8);
        }
        return value;
    }
    
    private void WriteFloat64(Stream stream, double value)
    {
        // Align to 8 bytes
        var padding = (8 - (stream.Position % 8)) % 8;
        for (int i = 0; i < (int)padding; i++)
            stream.WriteByte(0);
        
        var bytes = BitConverter.GetBytes(value);
        stream.Write(bytes);
    }
    
    private double ReadFloat64(Stream stream)
    {
        // Align to 8 bytes
        var padding = (8 - (stream.Position % 8)) % 8;
        for (int i = 0; i < (int)padding; i++)
            stream.ReadByte();
        
        var bytes = new byte[8];
        stream.ReadExactly(bytes, 0, 8);
        return BitConverter.ToDouble(bytes);
    }
    
    private void WriteString(Stream stream, string value)
    {
        var bytes = Encoding.UTF8.GetBytes(value);
        WriteSize(stream, bytes.Length);
        stream.Write(bytes);
    }
    
    private string ReadString(Stream stream)
    {
        var length = ReadSize(stream);
        var bytes = new byte[length];
        stream.ReadExactly(bytes, 0, length);
        return Encoding.UTF8.GetString(bytes);
    }
    
    private byte[] ReadUint8List(Stream stream)
    {
        var length = ReadSize(stream);
        var bytes = new byte[length];
        stream.ReadExactly(bytes, 0, length);
        return bytes;
    }
    
    private int[] ReadInt32List(Stream stream)
    {
        var length = ReadSize(stream);
        // Align to 4 bytes
        var padding = (4 - (stream.Position % 4)) % 4;
        for (int i = 0; i < (int)padding; i++)
            stream.ReadByte();
        
        var result = new int[length];
        for (int i = 0; i < length; i++)
            result[i] = ReadInt32(stream);
        return result;
    }
    
    private long[] ReadInt64List(Stream stream)
    {
        var length = ReadSize(stream);
        // Align to 8 bytes
        var padding = (8 - (stream.Position % 8)) % 8;
        for (int i = 0; i < (int)padding; i++)
            stream.ReadByte();
        
        var result = new long[length];
        for (int i = 0; i < length; i++)
            result[i] = ReadInt64(stream);
        return result;
    }
    
    private double[] ReadFloat64List(Stream stream)
    {
        var length = ReadSize(stream);
        // Align to 8 bytes
        var padding = (8 - (stream.Position % 8)) % 8;
        for (int i = 0; i < (int)padding; i++)
            stream.ReadByte();
        
        var result = new double[length];
        for (int i = 0; i < length; i++)
            result[i] = ReadFloat64(stream);
        return result;
    }
    
    private List<object?> ReadList(Stream stream)
    {
        var length = ReadSize(stream);
        var result = new List<object?>(length);
        for (int i = 0; i < length; i++)
            result.Add(ReadValue(stream));
        return result;
    }
    
    private Dictionary<object, object?> ReadMap(Stream stream)
    {
        var length = ReadSize(stream);
        var result = new Dictionary<object, object?>(length);
        for (int i = 0; i < length; i++)
        {
            var key = ReadValue(stream)!;
            var value = ReadValue(stream);
            result[key] = value;
        }
        return result;
    }
}

/// <summary>
/// Standard method codec matching Flutter's StandardMethodCodec.
/// </summary>
public sealed class StandardMethodCodec : MethodCodec
{
    /// <summary>
    /// Singleton instance.
    /// </summary>
    public static readonly StandardMethodCodec Instance = new();
    
    private StandardMethodCodec() { }
    
    /// <inheritdoc />
    public override byte[]? EncodeMessage<T>(T? message) where T : default
    {
        return StandardMessageCodec.Instance.EncodeMessage(message);
    }
    
    /// <inheritdoc />
    public override T? DecodeMessage<T>(byte[] message) where T : default
    {
        return StandardMessageCodec.Instance.DecodeMessage<T>(message);
    }
    
    /// <inheritdoc />
    public override byte[] EncodeMethodCall(MethodCall call)
    {
        using var stream = new MemoryStream();
        // Write method name
        var methodBytes = StandardMessageCodec.Instance.EncodeMessage(call.Method);
        stream.Write(methodBytes!);
        // Write arguments
        var argsBytes = StandardMessageCodec.Instance.EncodeMessage(call.Arguments);
        stream.Write(argsBytes!);
        return stream.ToArray();
    }
    
    /// <inheritdoc />
    public override MethodCall DecodeMethodCall(byte[] message)
    {
        using var stream = new MemoryStream(message);
        var method = ReadValue<string>(stream) ?? "";
        var args = ReadValue<object>(stream);
        return new MethodCall(method, args);
    }
    
    /// <inheritdoc />
    public override byte[] EncodeSuccessEnvelope(object? result)
    {
        using var stream = new MemoryStream();
        stream.WriteByte(0); // Success marker
        var resultBytes = StandardMessageCodec.Instance.EncodeMessage(result);
        stream.Write(resultBytes!);
        return stream.ToArray();
    }
    
    /// <inheritdoc />
    public override byte[] EncodeErrorEnvelope(string code, string? message, object? details)
    {
        using var stream = new MemoryStream();
        stream.WriteByte(1); // Error marker
        var codeBytes = StandardMessageCodec.Instance.EncodeMessage(code);
        stream.Write(codeBytes!);
        var messageBytes = StandardMessageCodec.Instance.EncodeMessage(message);
        stream.Write(messageBytes!);
        var detailsBytes = StandardMessageCodec.Instance.EncodeMessage(details);
        stream.Write(detailsBytes!);
        return stream.ToArray();
    }
    
    /// <inheritdoc />
    public override T? DecodeEnvelope<T>(byte[] envelope) where T : default
    {
        using var stream = new MemoryStream(envelope);
        var marker = stream.ReadByte();
        
        if (marker == 0)
        {
            // Success
            return ReadValue<T>(stream);
        }
        else
        {
            // Error
            var code = ReadValue<string>(stream) ?? "Unknown";
            var message = ReadValue<string>(stream);
            var details = ReadValue<object>(stream);
            throw new PlatformException(code, message, details);
        }
    }
    
    private T? ReadValue<T>(Stream stream)
    {
        var remaining = stream.Length - stream.Position;
        if (remaining == 0)
            return default;
        
        var bytes = new byte[remaining];
        stream.ReadExactly(bytes, 0, bytes.Length);
        return StandardMessageCodec.Instance.DecodeMessage<T>(bytes);
    }
}

/// <summary>
/// Exception thrown when a platform channel operation fails.
/// </summary>
public class PlatformException : Exception
{
    /// <summary>
    /// Gets the error code.
    /// </summary>
    public string Code { get; }
    
    /// <summary>
    /// Gets additional error details.
    /// </summary>
    public object? Details { get; }
    
    /// <summary>
    /// Creates a new platform exception.
    /// </summary>
    public PlatformException(string code, string? message = null, object? details = null)
        : base(message ?? code)
    {
        Code = code;
        Details = details;
    }
}
