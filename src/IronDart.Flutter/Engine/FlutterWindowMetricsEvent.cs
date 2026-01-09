using System.Runtime.InteropServices;

namespace IronDart.Flutter.Engine;

/// <summary>
/// Window metrics event sent to the Flutter engine.
/// </summary>
[StructLayout(LayoutKind.Sequential)]
public struct FlutterWindowMetricsEvent
{
    /// <summary>
    /// Size of this struct for versioning.
    /// </summary>
    public nuint StructSize;
    
    /// <summary>
    /// Physical width of the window in pixels.
    /// </summary>
    public nuint Width;
    
    /// <summary>
    /// Physical height of the window in pixels.
    /// </summary>
    public nuint Height;
    
    /// <summary>
    /// Device pixel ratio (DPI scale factor).
    /// </summary>
    public double PixelRatio;
    
    /// <summary>
    /// Physical left position.
    /// </summary>
    public nuint Left;
    
    /// <summary>
    /// Physical top position.
    /// </summary>
    public nuint Top;
    
    /// <summary>
    /// Physical padding top.
    /// </summary>
    public double PhysicalViewInsetTop;
    
    /// <summary>
    /// Physical padding right.
    /// </summary>
    public double PhysicalViewInsetRight;
    
    /// <summary>
    /// Physical padding bottom.
    /// </summary>
    public double PhysicalViewInsetBottom;
    
    /// <summary>
    /// Physical padding left.
    /// </summary>
    public double PhysicalViewInsetLeft;
    
    /// <summary>
    /// Physical padding top.
    /// </summary>
    public double PhysicalViewPaddingTop;
    
    /// <summary>
    /// Physical padding right.
    /// </summary>
    public double PhysicalViewPaddingRight;
    
    /// <summary>
    /// Physical padding bottom.
    /// </summary>
    public double PhysicalViewPaddingBottom;
    
    /// <summary>
    /// Physical padding left.
    /// </summary>
    public double PhysicalViewPaddingLeft;
    
    /// <summary>
    /// System gesture inset top.
    /// </summary>
    public double SystemGestureInsetTop;
    
    /// <summary>
    /// System gesture inset right.
    /// </summary>
    public double SystemGestureInsetRight;
    
    /// <summary>
    /// System gesture inset bottom.
    /// </summary>
    public double SystemGestureInsetBottom;
    
    /// <summary>
    /// System gesture inset left.
    /// </summary>
    public double SystemGestureInsetLeft;
    
    /// <summary>
    /// The identifier of the display this view is on.
    /// </summary>
    public long DisplayId;
    
    /// <summary>
    /// The unique ID for this view.
    /// </summary>
    public long ViewId;
    
    /// <summary>
    /// Creates a new window metrics event with the specified dimensions.
    /// </summary>
    public static FlutterWindowMetricsEvent Create(int width, int height, double pixelRatio, long viewId = 0)
    {
        return new FlutterWindowMetricsEvent
        {
            StructSize = (nuint)Marshal.SizeOf<FlutterWindowMetricsEvent>(),
            Width = (nuint)width,
            Height = (nuint)height,
            PixelRatio = pixelRatio,
            Left = 0,
            Top = 0,
            PhysicalViewInsetTop = 0,
            PhysicalViewInsetRight = 0,
            PhysicalViewInsetBottom = 0,
            PhysicalViewInsetLeft = 0,
            PhysicalViewPaddingTop = 0,
            PhysicalViewPaddingRight = 0,
            PhysicalViewPaddingBottom = 0,
            PhysicalViewPaddingLeft = 0,
            SystemGestureInsetTop = 0,
            SystemGestureInsetRight = 0,
            SystemGestureInsetBottom = 0,
            SystemGestureInsetLeft = 0,
            DisplayId = 0,
            ViewId = viewId,
        };
    }
}
