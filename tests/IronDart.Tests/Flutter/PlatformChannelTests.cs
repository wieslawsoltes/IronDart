using IronDart.Flutter.Channels;
using Xunit;

namespace IronDart.Tests.Flutter;

/// <summary>
/// Tests for Flutter platform channels.
/// </summary>
public class PlatformChannelTests
{
    [Fact]
    public void BasicMessageChannel_HasCorrectName()
    {
        var channel = new BasicMessageChannel<string>("test.channel", StringCodec.Instance);
        
        Assert.Equal("test.channel", channel.Name);
    }
    
    [Fact]
    public void BasicMessageChannel_HandlesMessage()
    {
        var channel = new BasicMessageChannel<string>("test.channel", StringCodec.Instance);
        string? receivedMessage = null;
        
        channel.SetMessageHandler((message, reply) =>
        {
            receivedMessage = message;
            reply?.Invoke("response");
        });
        
        var messageBytes = System.Text.Encoding.UTF8.GetBytes("Hello");
        var response = channel.HandleMessage(messageBytes);
        
        Assert.Equal("Hello", receivedMessage);
        Assert.NotNull(response);
    }
    
    [Fact]
    public void BasicMessageChannel_ReturnsNullForNoHandler()
    {
        var channel = new BasicMessageChannel<string>("test.channel", StringCodec.Instance);
        
        var messageBytes = System.Text.Encoding.UTF8.GetBytes("Hello");
        var response = channel.HandleMessage(messageBytes);
        
        Assert.Null(response);
    }
    
    [Fact]
    public void MethodChannel_HasCorrectName()
    {
        var channel = new MethodChannel("test.method", JsonMethodCodec.Instance);
        
        Assert.Equal("test.method", channel.Name);
    }
    
    [Fact]
    public async Task MethodChannel_HandlesCatchAllHandler()
    {
        var channel = new MethodChannel("test.channel", JsonMethodCodec.Instance);
        string? calledMethod = null;
        
        channel.SetMethodCallHandler(async (method, args) =>
        {
            calledMethod = method;
            return "handled";
        });
        
        var callBytes = JsonMethodCodec.Instance.EncodeMethodCall(
            new MethodCall("testMethod", null));
        
        var response = await channel.HandleMethodCall(callBytes);
        
        Assert.Equal("testMethod", calledMethod);
        Assert.NotNull(response);
    }
    
    [Fact]
    public async Task MethodChannel_ReturnsErrorForUnhandledMethod()
    {
        var channel = new MethodChannel("test.channel", JsonMethodCodec.Instance);
        
        var callBytes = JsonMethodCodec.Instance.EncodeMethodCall(
            new MethodCall("unknownMethod", null));
        
        var response = await channel.HandleMethodCall(callBytes);
        
        Assert.NotNull(response);
        // Response should be an error envelope
        var json = System.Text.Encoding.UTF8.GetString(response);
        Assert.Contains("MissingPluginException", json);
    }
    
    [Fact]
    public async Task MethodChannel_HandlesSpecificMethod()
    {
        var channel = new MethodChannel("test.channel", JsonMethodCodec.Instance);
        
        channel.SetMethodCallHandler("specificMethod", async (args) =>
        {
            return "specific response";
        });
        
        var callBytes = JsonMethodCodec.Instance.EncodeMethodCall(
            new MethodCall("specificMethod", null));
        
        var response = await channel.HandleMethodCall(callBytes);
        
        Assert.NotNull(response);
    }
    
    [Fact]
    public void EventChannel_HasCorrectName()
    {
        var channel = new EventChannel("test.events", JsonMethodCodec.Instance);
        
        Assert.Equal("test.events", channel.Name);
    }
    
    [Fact]
    public void MethodCall_StoresMethodAndArguments()
    {
        var args = new { key = "value" };
        var call = new MethodCall("test.method", args);
        
        Assert.Equal("test.method", call.Method);
        Assert.Equal(args, call.Arguments);
    }
    
    [Fact]
    public void PlatformException_StoresCodeAndDetails()
    {
        var ex = new PlatformException("ERROR_CODE", "Error message", new { extra = "info" });
        
        Assert.Equal("ERROR_CODE", ex.Code);
        Assert.Equal("Error message", ex.Message);
        Assert.NotNull(ex.Details);
    }
    
    [Fact]
    public void PlatformException_UsesCodeAsMessageWhenNull()
    {
        var ex = new PlatformException("ERROR_CODE");
        
        Assert.Equal("ERROR_CODE", ex.Code);
        Assert.Equal("ERROR_CODE", ex.Message);
    }
}
