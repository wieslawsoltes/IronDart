using IronDart.Flutter.Engine;

namespace IronDart.Flutter.Window;

/// <summary>
/// Abstract base class for platform-specific window implementations.
/// </summary>
public abstract class FlutterWindow : IDisposable
{
    private bool _disposed;
    
    /// <summary>
    /// Gets the current width of the window in physical pixels.
    /// </summary>
    public abstract int Width { get; }
    
    /// <summary>
    /// Gets the current height of the window in physical pixels.
    /// </summary>
    public abstract int Height { get; }
    
    /// <summary>
    /// Gets the device pixel ratio (DPI scale factor).
    /// </summary>
    public abstract double PixelRatio { get; }
    
    /// <summary>
    /// Gets whether the window is currently visible.
    /// </summary>
    public abstract bool IsVisible { get; }
    
    /// <summary>
    /// Gets or sets the window title.
    /// </summary>
    public abstract string Title { get; set; }
    
    /// <summary>
    /// Event raised when the window is resized.
    /// </summary>
    public event Action<int, int, double>? Resized;
    
    /// <summary>
    /// Event raised when a pointer event occurs.
    /// </summary>
    public event Action<FlutterPointerEvent>? PointerEvent;
    
    /// <summary>
    /// Event raised when a key event occurs.
    /// </summary>
    public event Action<FlutterKeyEvent>? KeyEvent;
    
    /// <summary>
    /// Event raised when the window is closing.
    /// </summary>
    public event Action? Closing;
    
    /// <summary>
    /// Event raised when a frame should be rendered.
    /// </summary>
    public event Action? FrameRequested;
    
    /// <summary>
    /// Shows the window.
    /// </summary>
    public abstract void Show();
    
    /// <summary>
    /// Hides the window.
    /// </summary>
    public abstract void Hide();
    
    /// <summary>
    /// Closes the window.
    /// </summary>
    public abstract void Close();
    
    /// <summary>
    /// Runs the window's event loop.
    /// </summary>
    public abstract void RunEventLoop();
    
    /// <summary>
    /// Requests a new frame to be rendered.
    /// </summary>
    public abstract void RequestFrame();
    
    /// <summary>
    /// Sets the cursor type.
    /// </summary>
    public abstract void SetCursor(CursorType cursor);
    
    /// <summary>
    /// Makes the OpenGL context current (for OpenGL-based rendering).
    /// </summary>
    public abstract bool MakeCurrent();
    
    /// <summary>
    /// Clears the OpenGL context.
    /// </summary>
    public abstract bool ClearCurrent();
    
    /// <summary>
    /// Presents the rendered frame.
    /// </summary>
    public abstract bool Present();
    
    /// <summary>
    /// Gets the FBO ID (for OpenGL-based rendering).
    /// </summary>
    public abstract uint GetFboId();
    
    /// <summary>
    /// Resolves an OpenGL procedure address.
    /// </summary>
    public abstract IntPtr GetProcAddress(string procName);
    
    /// <summary>
    /// Raises the Resized event.
    /// </summary>
    protected void OnResized(int width, int height, double pixelRatio)
    {
        Resized?.Invoke(width, height, pixelRatio);
    }
    
    /// <summary>
    /// Raises the PointerEvent event.
    /// </summary>
    protected void OnPointerEvent(FlutterPointerEvent evt)
    {
        PointerEvent?.Invoke(evt);
    }
    
    /// <summary>
    /// Raises the KeyEvent event.
    /// </summary>
    protected void OnKeyEvent(FlutterKeyEvent evt)
    {
        KeyEvent?.Invoke(evt);
    }
    
    /// <summary>
    /// Raises the Closing event.
    /// </summary>
    protected void OnClosing()
    {
        Closing?.Invoke();
    }
    
    /// <summary>
    /// Raises the FrameRequested event.
    /// </summary>
    protected void OnFrameRequested()
    {
        FrameRequested?.Invoke();
    }
    
    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
            return;
        
        _disposed = true;
        DisposeCore();
        GC.SuppressFinalize(this);
    }
    
    /// <summary>
    /// Override to perform cleanup.
    /// </summary>
    protected abstract void DisposeCore();
}

/// <summary>
/// Standard cursor types.
/// </summary>
public enum CursorType
{
    /// <summary>
    /// Default arrow cursor.
    /// </summary>
    Arrow,
    
    /// <summary>
    /// I-beam cursor for text editing.
    /// </summary>
    IBeam,
    
    /// <summary>
    /// Pointing hand cursor.
    /// </summary>
    Hand,
    
    /// <summary>
    /// Crosshair cursor.
    /// </summary>
    Crosshair,
    
    /// <summary>
    /// Horizontal resize cursor.
    /// </summary>
    ResizeLeftRight,
    
    /// <summary>
    /// Vertical resize cursor.
    /// </summary>
    ResizeUpDown,
    
    /// <summary>
    /// Wait/busy cursor.
    /// </summary>
    Wait,
    
    /// <summary>
    /// Forbidden/not-allowed cursor.
    /// </summary>
    Forbidden,
    
    /// <summary>
    /// Hidden cursor.
    /// </summary>
    None,
}
