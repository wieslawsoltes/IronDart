using IronDart.Flutter.Engine;

namespace IronDart.Flutter.Window;

/// <summary>
/// GTK-based Flutter window implementation for Linux.
/// This is a stub implementation - actual GTK integration requires native GTK libraries.
/// </summary>
public sealed class GtkFlutterWindow : FlutterWindow
{
    private readonly FlutterWindowOptions _options;
    private string _title;
    private int _width;
    private int _height;
    private bool _isVisible;
    
    /// <inheritdoc />
    public override int Width => _width;
    
    /// <inheritdoc />
    public override int Height => _height;
    
    /// <inheritdoc />
    public override double PixelRatio => 1.0; // TODO: Get from GDK
    
    /// <inheritdoc />
    public override bool IsVisible => _isVisible;
    
    /// <inheritdoc />
    public override string Title
    {
        get => _title;
        set => _title = value;
    }
    
    /// <summary>
    /// Creates a new GTK Flutter window.
    /// </summary>
    public GtkFlutterWindow(FlutterWindowOptions options)
    {
        _options = options;
        _title = options.Title;
        _width = options.Width;
        _height = options.Height;
        
        // TODO: Initialize GTK and create window
        // gtk_init(nullptr, nullptr);
        // window = gtk_window_new(GTK_WINDOW_TOPLEVEL);
    }
    
    /// <inheritdoc />
    public override void Show()
    {
        _isVisible = true;
        // TODO: gtk_widget_show_all(window);
    }
    
    /// <inheritdoc />
    public override void Hide()
    {
        _isVisible = false;
        // TODO: gtk_widget_hide(window);
    }
    
    /// <inheritdoc />
    public override void Close()
    {
        // TODO: gtk_window_close(window);
    }
    
    /// <inheritdoc />
    public override void RunEventLoop()
    {
        // TODO: gtk_main();
        throw new NotImplementedException("GTK window event loop not implemented");
    }
    
    /// <inheritdoc />
    public override void RequestFrame()
    {
        // TODO: gtk_widget_queue_draw(window);
    }
    
    /// <inheritdoc />
    public override void SetCursor(CursorType cursor)
    {
        // TODO: gdk_window_set_cursor(window, cursor);
    }
    
    /// <inheritdoc />
    public override bool MakeCurrent()
    {
        // TODO: Implement EGL/GLX context
        return false;
    }
    
    /// <inheritdoc />
    public override bool ClearCurrent()
    {
        return false;
    }
    
    /// <inheritdoc />
    public override bool Present()
    {
        return false;
    }
    
    /// <inheritdoc />
    public override uint GetFboId() => 0;
    
    /// <inheritdoc />
    public override IntPtr GetProcAddress(string procName)
    {
        return IntPtr.Zero;
    }
    
    /// <inheritdoc />
    protected override void DisposeCore()
    {
        // TODO: gtk_widget_destroy(window);
    }
}
