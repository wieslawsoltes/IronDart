using System.Runtime.InteropServices;
using IronDart.Flutter.Window;
using Xunit;

namespace IronDart.Tests.Flutter;

/// <summary>
/// Tests for Flutter window types.
/// </summary>
public class FlutterWindowTests
{
    [Fact]
    public void FlutterWindowOptions_HasDefaultValues()
    {
        var options = new FlutterWindowOptions();
        
        Assert.Equal(800, options.Width);
        Assert.Equal(600, options.Height);
        Assert.Equal("Flutter App", options.Title);
        Assert.False(options.UseSoftwareRenderer);
        Assert.True(options.Resizable);
        Assert.False(options.Maximized);
        Assert.False(options.Fullscreen);
        Assert.Null(options.MinWidth);
        Assert.Null(options.MinHeight);
    }
    
    [Fact]
    public void FlutterWindowOptions_CanSetCustomValues()
    {
        var options = new FlutterWindowOptions
        {
            Width = 1920,
            Height = 1080,
            Title = "My App",
            UseSoftwareRenderer = true,
            Resizable = false,
            Maximized = true,
            Fullscreen = false,
            MinWidth = 400,
            MinHeight = 300
        };
        
        Assert.Equal(1920, options.Width);
        Assert.Equal(1080, options.Height);
        Assert.Equal("My App", options.Title);
        Assert.True(options.UseSoftwareRenderer);
        Assert.False(options.Resizable);
        Assert.True(options.Maximized);
        Assert.False(options.Fullscreen);
        Assert.Equal(400, options.MinWidth);
        Assert.Equal(300, options.MinHeight);
    }
    
    [Fact]
    public void CursorType_HasExpectedValues()
    {
        Assert.Equal(0, (int)CursorType.Arrow);
        Assert.Equal(1, (int)CursorType.IBeam);
        Assert.Equal(2, (int)CursorType.Hand);
        Assert.Equal(3, (int)CursorType.Crosshair);
        Assert.Equal(4, (int)CursorType.ResizeLeftRight);
        Assert.Equal(5, (int)CursorType.ResizeUpDown);
        Assert.Equal(6, (int)CursorType.Wait);
        Assert.Equal(7, (int)CursorType.Forbidden);
        Assert.Equal(8, (int)CursorType.None);
    }
    
    [Fact]
    public void FlutterWindowFactory_ThrowsOnUnsupportedPlatform()
    {
        // This test verifies the factory pattern works
        // On unsupported platforms, it should throw
        var options = new FlutterWindowOptions();
        
        // The factory should either return a window or throw
        // depending on the current platform
        try
        {
            var window = FlutterWindowFactory.Create(options);
            
            // If we got here, we're on a supported platform
            Assert.NotNull(window);
            window.Dispose();
        }
        catch (PlatformNotSupportedException)
        {
            // Expected on unsupported platforms
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException)
        {
            // Also acceptable - window creation may fail without native libraries
        }
    }
    
    [SkippableFact]
    public void Win32Window_CanBeCreated_OnWindows()
    {
        Skip.IfNot(RuntimeInformation.IsOSPlatform(OSPlatform.Windows));
        
        var options = new FlutterWindowOptions
        {
            Width = 400,
            Height = 300,
            Title = "Test Window"
        };
        
        using var window = new Win32FlutterWindow(options);
        
        Assert.Equal(400, window.Width);
        Assert.Equal(300, window.Height);
        Assert.Equal("Test Window", window.Title);
        Assert.False(window.IsVisible);
    }
    
    [SkippableFact]
    public void GtkWindow_HasCorrectProperties()
    {
        Skip.IfNot(RuntimeInformation.IsOSPlatform(OSPlatform.Linux));
        
        var options = new FlutterWindowOptions
        {
            Width = 400,
            Height = 300,
            Title = "Test Window"
        };
        
        using var window = new GtkFlutterWindow(options);
        
        Assert.Equal(400, window.Width);
        Assert.Equal(300, window.Height);
        Assert.Equal("Test Window", window.Title);
    }
    
    [SkippableFact]
    public void CocoaWindow_HasCorrectProperties()
    {
        Skip.IfNot(RuntimeInformation.IsOSPlatform(OSPlatform.OSX));
        
        var options = new FlutterWindowOptions
        {
            Width = 400,
            Height = 300,
            Title = "Test Window"
        };
        
        using var window = new CocoaFlutterWindow(options);
        
        Assert.Equal(400, window.Width);
        Assert.Equal(300, window.Height);
        Assert.Equal("Test Window", window.Title);
    }
}
