using System.Runtime.InteropServices;

namespace IronDart.Flutter.Window;

/// <summary>
/// Factory for creating platform-specific Flutter windows.
/// </summary>
public static class FlutterWindowFactory
{
    /// <summary>
    /// Creates a new Flutter window for the current platform.
    /// </summary>
    /// <param name="options">Window creation options.</param>
    /// <returns>A platform-specific window implementation.</returns>
    public static FlutterWindow Create(FlutterWindowOptions options)
    {
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            return new Win32FlutterWindow(options);
        }
        else if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
        {
            return new GtkFlutterWindow(options);
        }
        else if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
        {
            return new CocoaFlutterWindow(options);
        }
        else
        {
            throw new PlatformNotSupportedException("Current platform is not supported for Flutter windows.");
        }
    }
}

/// <summary>
/// Options for creating a Flutter window.
/// </summary>
public sealed class FlutterWindowOptions
{
    /// <summary>
    /// Gets or sets the initial window width.
    /// </summary>
    public int Width { get; init; } = 800;
    
    /// <summary>
    /// Gets or sets the initial window height.
    /// </summary>
    public int Height { get; init; } = 600;
    
    /// <summary>
    /// Gets or sets the window title.
    /// </summary>
    public string Title { get; init; } = "Flutter App";
    
    /// <summary>
    /// Gets or sets whether to use software rendering.
    /// </summary>
    public bool UseSoftwareRenderer { get; init; }
    
    /// <summary>
    /// Gets or sets whether the window should be resizable.
    /// </summary>
    public bool Resizable { get; init; } = true;
    
    /// <summary>
    /// Gets or sets whether the window should start maximized.
    /// </summary>
    public bool Maximized { get; init; }
    
    /// <summary>
    /// Gets or sets whether the window should be fullscreen.
    /// </summary>
    public bool Fullscreen { get; init; }
    
    /// <summary>
    /// Gets or sets the minimum window width.
    /// </summary>
    public int? MinWidth { get; init; }
    
    /// <summary>
    /// Gets or sets the minimum window height.
    /// </summary>
    public int? MinHeight { get; init; }
}
