using System.Runtime.InteropServices;
using IronDart.Flutter.Engine;
using Xunit;

namespace IronDart.Tests.Flutter;

/// <summary>
/// Tests for Flutter engine P/Invoke types and structures.
/// </summary>
public class FlutterEngineTypesTests
{
    [Fact]
    public void FlutterEngineResult_HasCorrectValues()
    {
        Assert.Equal(0, (int)FlutterEngineResult.Success);
        Assert.Equal(1, (int)FlutterEngineResult.InvalidArguments);
        Assert.Equal(2, (int)FlutterEngineResult.InvalidLibraryVersion);
        Assert.Equal(3, (int)FlutterEngineResult.InternalInconsistency);
    }
    
    [Fact]
    public void FlutterRendererType_HasCorrectValues()
    {
        Assert.Equal(0, (int)FlutterRendererType.OpenGL);
        Assert.Equal(1, (int)FlutterRendererType.Software);
        Assert.Equal(2, (int)FlutterRendererType.Metal);
        Assert.Equal(3, (int)FlutterRendererType.Vulkan);
    }
    
    [Fact]
    public void FlutterPointerPhase_HasCorrectValues()
    {
        Assert.Equal(0, (int)FlutterPointerPhase.Cancel);
        Assert.Equal(1, (int)FlutterPointerPhase.Up);
        Assert.Equal(2, (int)FlutterPointerPhase.Down);
        Assert.Equal(3, (int)FlutterPointerPhase.Move);
        Assert.Equal(4, (int)FlutterPointerPhase.Add);
        Assert.Equal(5, (int)FlutterPointerPhase.Remove);
        Assert.Equal(6, (int)FlutterPointerPhase.Hover);
    }
    
    [Fact]
    public void FlutterPointerDeviceKind_HasCorrectValues()
    {
        Assert.Equal(0, (int)FlutterPointerDeviceKind.Mouse);
        Assert.Equal(1, (int)FlutterPointerDeviceKind.Touch);
        Assert.Equal(2, (int)FlutterPointerDeviceKind.Stylus);
    }
    
    [Fact]
    public void FlutterKeyEventType_HasCorrectValues()
    {
        Assert.Equal(0, (int)FlutterKeyEventType.Down);
        Assert.Equal(1, (int)FlutterKeyEventType.Up);
        Assert.Equal(2, (int)FlutterKeyEventType.Repeat);
    }
    
    [Fact]
    public void FlutterPointerButtons_HasCorrectFlags()
    {
        Assert.Equal(0, (int)FlutterPointerButtons.None);
        Assert.Equal(1, (int)FlutterPointerButtons.Primary);
        Assert.Equal(2, (int)FlutterPointerButtons.Secondary);
        Assert.Equal(4, (int)FlutterPointerButtons.Middle);
        
        var combined = FlutterPointerButtons.Primary | FlutterPointerButtons.Secondary;
        Assert.True(combined.HasFlag(FlutterPointerButtons.Primary));
        Assert.True(combined.HasFlag(FlutterPointerButtons.Secondary));
    }
    
    [Fact]
    public void FlutterWindowMetricsEvent_Create_SetsCorrectValues()
    {
        var metrics = FlutterWindowMetricsEvent.Create(800, 600, 2.0, 1);
        
        Assert.Equal((nuint)800, metrics.Width);
        Assert.Equal((nuint)600, metrics.Height);
        Assert.Equal(2.0, metrics.PixelRatio);
        Assert.Equal(1, metrics.ViewId);
        Assert.True(metrics.StructSize > 0);
    }
    
    [Fact]
    public void FlutterPointerEvent_Create_SetsCorrectValues()
    {
        var evt = FlutterPointerEvent.Create(
            FlutterPointerPhase.Down,
            100.0,
            200.0,
            device: 1,
            deviceKind: FlutterPointerDeviceKind.Mouse,
            buttons: (long)FlutterPointerButtons.Primary);
        
        Assert.Equal(FlutterPointerPhase.Down, evt.Phase);
        Assert.Equal(100.0, evt.X);
        Assert.Equal(200.0, evt.Y);
        Assert.Equal(1, evt.Device);
        Assert.Equal(FlutterPointerDeviceKind.Mouse, evt.DeviceKind);
        Assert.Equal((long)FlutterPointerButtons.Primary, evt.Buttons);
    }
    
    [Fact]
    public void FlutterPointerEvent_CreateScroll_SetsCorrectValues()
    {
        var evt = FlutterPointerEvent.CreateScroll(100.0, 200.0, 10.0, -20.0);
        
        Assert.Equal(FlutterPointerPhase.Hover, evt.Phase);
        Assert.Equal(FlutterPointerSignalKind.Scroll, evt.SignalKind);
        Assert.Equal(100.0, evt.X);
        Assert.Equal(200.0, evt.Y);
        Assert.Equal(10.0, evt.ScrollDeltaX);
        Assert.Equal(-20.0, evt.ScrollDeltaY);
    }
    
    [Fact]
    public void FlutterKeyEvent_Create_SetsCorrectValues()
    {
        var evt = FlutterKeyEvent.Create(
            FlutterKeyEventType.Down,
            physical: 0x1E,  // 'A' scan code
            logical: 0x61);  // 'a' character
        
        Assert.Equal(FlutterKeyEventType.Down, evt.Type);
        Assert.Equal(0x1Eul, evt.Physical);
        Assert.Equal(0x61ul, evt.Logical);
    }
    
    [Fact]
    public void FlutterAccessibilityFeature_HasCorrectFlags()
    {
        var features = FlutterAccessibilityFeature.AccessibleNavigation 
                     | FlutterAccessibilityFeature.ReduceMotion;
        
        Assert.True(features.HasFlag(FlutterAccessibilityFeature.AccessibleNavigation));
        Assert.True(features.HasFlag(FlutterAccessibilityFeature.ReduceMotion));
        Assert.False(features.HasFlag(FlutterAccessibilityFeature.InvertColors));
    }
    
    [Fact]
    public void FlutterSemanticsAction_HasCorrectFlags()
    {
        var actions = FlutterSemanticsAction.Tap | FlutterSemanticsAction.LongPress;
        
        Assert.True(actions.HasFlag(FlutterSemanticsAction.Tap));
        Assert.True(actions.HasFlag(FlutterSemanticsAction.LongPress));
        Assert.False(actions.HasFlag(FlutterSemanticsAction.ScrollUp));
    }
    
    [Fact]
    public void StructSizes_ArePositive()
    {
        Assert.True(Marshal.SizeOf<FlutterWindowMetricsEvent>() > 0);
        Assert.True(Marshal.SizeOf<FlutterPointerEvent>() > 0);
        Assert.True(Marshal.SizeOf<FlutterKeyEvent>() > 0);
        Assert.True(Marshal.SizeOf<FlutterRendererConfig>() > 0);
        Assert.True(Marshal.SizeOf<FlutterProjectArgs>() > 0);
        Assert.True(Marshal.SizeOf<FlutterPlatformMessage>() > 0);
    }
}
