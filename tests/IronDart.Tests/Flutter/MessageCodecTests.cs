using IronDart.Flutter.Channels;
using Xunit;

namespace IronDart.Tests.Flutter;

/// <summary>
/// Tests for Flutter platform channel message codecs.
/// </summary>
public class MessageCodecTests
{
    [Fact]
    public void BinaryCodec_EncodesBytes()
    {
        var codec = BinaryCodec.Instance;
        var data = new byte[] { 1, 2, 3, 4, 5 };
        
        var encoded = codec.EncodeMessage(data);
        
        Assert.NotNull(encoded);
        Assert.Equal(data, encoded);
    }
    
    [Fact]
    public void BinaryCodec_DecodesBytes()
    {
        var codec = BinaryCodec.Instance;
        var data = new byte[] { 1, 2, 3, 4, 5 };
        
        var decoded = codec.DecodeMessage<byte[]>(data);
        
        Assert.NotNull(decoded);
        Assert.Equal(data, decoded);
    }
    
    [Fact]
    public void StringCodec_EncodesString()
    {
        var codec = StringCodec.Instance;
        var text = "Hello, Flutter!";
        
        var encoded = codec.EncodeMessage(text);
        
        Assert.NotNull(encoded);
        Assert.Equal(System.Text.Encoding.UTF8.GetBytes(text), encoded);
    }
    
    [Fact]
    public void StringCodec_DecodesString()
    {
        var codec = StringCodec.Instance;
        var bytes = System.Text.Encoding.UTF8.GetBytes("Hello, .NET!");
        
        var decoded = codec.DecodeMessage<string>(bytes);
        
        Assert.Equal("Hello, .NET!", decoded);
    }
    
    [Fact]
    public void JsonMessageCodec_EncodesObject()
    {
        var codec = JsonMessageCodec.Instance;
        var obj = new { name = "test", value = 42 };
        
        var encoded = codec.EncodeMessage(obj);
        
        Assert.NotNull(encoded);
        var json = System.Text.Encoding.UTF8.GetString(encoded);
        Assert.Contains("test", json);
        Assert.Contains("42", json);
    }
    
    [Fact]
    public void JsonMessageCodec_EncodesNull()
    {
        var codec = JsonMessageCodec.Instance;
        
        var encoded = codec.EncodeMessage<object?>(null);
        
        Assert.Null(encoded);
    }
    
    [Fact]
    public void JsonMethodCodec_EncodesMethodCall()
    {
        var codec = JsonMethodCodec.Instance;
        var call = new MethodCall("test.method", new { arg1 = "value" });
        
        var encoded = codec.EncodeMethodCall(call);
        
        Assert.NotNull(encoded);
        var json = System.Text.Encoding.UTF8.GetString(encoded);
        Assert.Contains("test.method", json);
    }
    
    [Fact]
    public void JsonMethodCodec_DecodesMethodCall()
    {
        var codec = JsonMethodCodec.Instance;
        var json = """{"method":"test.method","args":{"key":"value"}}""";
        var bytes = System.Text.Encoding.UTF8.GetBytes(json);
        
        var call = codec.DecodeMethodCall(bytes);
        
        Assert.Equal("test.method", call.Method);
        Assert.NotNull(call.Arguments);
    }
    
    [Fact]
    public void JsonMethodCodec_EncodesSuccessEnvelope()
    {
        var codec = JsonMethodCodec.Instance;
        
        var encoded = codec.EncodeSuccessEnvelope("success");
        
        Assert.NotNull(encoded);
        var json = System.Text.Encoding.UTF8.GetString(encoded);
        Assert.Contains("success", json);
    }
    
    [Fact]
    public void JsonMethodCodec_EncodesErrorEnvelope()
    {
        var codec = JsonMethodCodec.Instance;
        
        var encoded = codec.EncodeErrorEnvelope("ERROR_CODE", "Error message", null);
        
        Assert.NotNull(encoded);
        var json = System.Text.Encoding.UTF8.GetString(encoded);
        Assert.Contains("ERROR_CODE", json);
        Assert.Contains("Error message", json);
    }
    
    [Fact]
    public void StandardMessageCodec_EncodesNull()
    {
        var codec = StandardMessageCodec.Instance;
        
        var encoded = codec.EncodeMessage<object?>(null);
        
        Assert.NotNull(encoded);
        Assert.Single(encoded);
        Assert.Equal(0, encoded[0]); // Null marker
    }
    
    [Fact]
    public void StandardMessageCodec_EncodesBoolean()
    {
        var codec = StandardMessageCodec.Instance;
        
        var encodedTrue = codec.EncodeMessage(true);
        var encodedFalse = codec.EncodeMessage(false);
        
        Assert.NotNull(encodedTrue);
        Assert.NotNull(encodedFalse);
        Assert.Equal(1, encodedTrue[0]); // True marker
        Assert.Equal(2, encodedFalse[0]); // False marker
    }
    
    [Fact]
    public void StandardMessageCodec_EncodesInt32()
    {
        var codec = StandardMessageCodec.Instance;
        
        var encoded = codec.EncodeMessage(42);
        
        Assert.NotNull(encoded);
        Assert.Equal(3, encoded[0]); // Int32 marker
    }
    
    [Fact]
    public void StandardMessageCodec_EncodesString()
    {
        var codec = StandardMessageCodec.Instance;
        
        var encoded = codec.EncodeMessage("Hello");
        
        Assert.NotNull(encoded);
        Assert.Equal(7, encoded[0]); // String marker
    }
    
    [Fact]
    public void StandardMethodCodec_EncodesMethodCall()
    {
        var codec = StandardMethodCodec.Instance;
        var call = new MethodCall("test.method", null);
        
        var encoded = codec.EncodeMethodCall(call);
        
        Assert.NotNull(encoded);
        Assert.True(encoded.Length > 0);
    }
    
    [Fact]
    public void StandardMethodCodec_EncodesSuccessEnvelope()
    {
        var codec = StandardMethodCodec.Instance;
        
        var encoded = codec.EncodeSuccessEnvelope("result");
        
        Assert.NotNull(encoded);
        Assert.Equal(0, encoded[0]); // Success marker
    }
    
    [Fact]
    public void StandardMethodCodec_EncodesErrorEnvelope()
    {
        var codec = StandardMethodCodec.Instance;
        
        var encoded = codec.EncodeErrorEnvelope("CODE", "message", null);
        
        Assert.NotNull(encoded);
        Assert.Equal(1, encoded[0]); // Error marker
    }
}
