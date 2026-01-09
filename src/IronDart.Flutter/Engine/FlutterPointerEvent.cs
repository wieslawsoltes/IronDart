using System.Runtime.InteropServices;

namespace IronDart.Flutter.Engine;

/// <summary>
/// Pointer event sent to the Flutter engine.
/// </summary>
[StructLayout(LayoutKind.Sequential)]
public struct FlutterPointerEvent
{
    /// <summary>
    /// Size of this struct for versioning.
    /// </summary>
    public nuint StructSize;
    
    /// <summary>
    /// The phase of the pointer event.
    /// </summary>
    public FlutterPointerPhase Phase;
    
    /// <summary>
    /// Timestamp of the event in microseconds.
    /// </summary>
    public nuint Timestamp;
    
    /// <summary>
    /// X coordinate in physical pixels.
    /// </summary>
    public double X;
    
    /// <summary>
    /// Y coordinate in physical pixels.
    /// </summary>
    public double Y;
    
    /// <summary>
    /// Unique identifier for this pointer device.
    /// </summary>
    public int Device;
    
    /// <summary>
    /// The signal kind.
    /// </summary>
    public FlutterPointerSignalKind SignalKind;
    
    /// <summary>
    /// Scroll delta X (for scroll events).
    /// </summary>
    public double ScrollDeltaX;
    
    /// <summary>
    /// Scroll delta Y (for scroll events).
    /// </summary>
    public double ScrollDeltaY;
    
    /// <summary>
    /// The device kind (mouse, touch, stylus).
    /// </summary>
    public FlutterPointerDeviceKind DeviceKind;
    
    /// <summary>
    /// Button pressed state.
    /// </summary>
    public long Buttons;
    
    /// <summary>
    /// Pan X delta.
    /// </summary>
    public double PanX;
    
    /// <summary>
    /// Pan Y delta.
    /// </summary>
    public double PanY;
    
    /// <summary>
    /// Scale factor for pinch gestures.
    /// </summary>
    public double Scale;
    
    /// <summary>
    /// Rotation angle.
    /// </summary>
    public double Rotation;
    
    /// <summary>
    /// The view ID associated with this event.
    /// </summary>
    public long ViewId;
    
    /// <summary>
    /// Creates a pointer event with basic parameters.
    /// </summary>
    public static FlutterPointerEvent Create(
        FlutterPointerPhase phase,
        double x,
        double y,
        int device = 0,
        FlutterPointerDeviceKind deviceKind = FlutterPointerDeviceKind.Mouse,
        long buttons = 0,
        long viewId = 0)
    {
        var timestamp = (nuint)(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() * 1000);
        return new FlutterPointerEvent
        {
            StructSize = (nuint)Marshal.SizeOf<FlutterPointerEvent>(),
            Phase = phase,
            Timestamp = timestamp,
            X = x,
            Y = y,
            Device = device,
            SignalKind = FlutterPointerSignalKind.None,
            ScrollDeltaX = 0,
            ScrollDeltaY = 0,
            DeviceKind = deviceKind,
            Buttons = buttons,
            PanX = 0,
            PanY = 0,
            Scale = 1.0,
            Rotation = 0,
            ViewId = viewId,
        };
    }
    
    /// <summary>
    /// Creates a scroll event.
    /// </summary>
    public static FlutterPointerEvent CreateScroll(
        double x,
        double y,
        double deltaX,
        double deltaY,
        int device = 0,
        long viewId = 0)
    {
        var timestamp = (nuint)(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() * 1000);
        return new FlutterPointerEvent
        {
            StructSize = (nuint)Marshal.SizeOf<FlutterPointerEvent>(),
            Phase = FlutterPointerPhase.Hover,
            Timestamp = timestamp,
            X = x,
            Y = y,
            Device = device,
            SignalKind = FlutterPointerSignalKind.Scroll,
            ScrollDeltaX = deltaX,
            ScrollDeltaY = deltaY,
            DeviceKind = FlutterPointerDeviceKind.Mouse,
            Buttons = 0,
            PanX = 0,
            PanY = 0,
            Scale = 1.0,
            Rotation = 0,
            ViewId = viewId,
        };
    }
}

/// <summary>
/// Phase of a pointer event.
/// </summary>
public enum FlutterPointerPhase
{
    /// <summary>
    /// The pointer has been cancelled.
    /// </summary>
    Cancel = 0,
    
    /// <summary>
    /// The pointer is up (mouse button released, touch ended).
    /// </summary>
    Up = 1,
    
    /// <summary>
    /// The pointer is down (mouse button pressed, touch started).
    /// </summary>
    Down = 2,
    
    /// <summary>
    /// The pointer has moved while down.
    /// </summary>
    Move = 3,
    
    /// <summary>
    /// A new pointer has been added.
    /// </summary>
    Add = 4,
    
    /// <summary>
    /// A pointer has been removed.
    /// </summary>
    Remove = 5,
    
    /// <summary>
    /// The pointer is hovering (mouse over without buttons).
    /// </summary>
    Hover = 6,
    
    /// <summary>
    /// The pointer is panning (trackpad gesture).
    /// </summary>
    PanZoomStart = 7,
    
    /// <summary>
    /// The pan/zoom gesture is updating.
    /// </summary>
    PanZoomUpdate = 8,
    
    /// <summary>
    /// The pan/zoom gesture has ended.
    /// </summary>
    PanZoomEnd = 9,
}

/// <summary>
/// Kind of pointer signal.
/// </summary>
public enum FlutterPointerSignalKind
{
    /// <summary>
    /// No signal.
    /// </summary>
    None = 0,
    
    /// <summary>
    /// A scroll event.
    /// </summary>
    Scroll = 1,
    
    /// <summary>
    /// A scroll inertia cancel event.
    /// </summary>
    ScrollInertiaCancel = 2,
    
    /// <summary>
    /// A scale event.
    /// </summary>
    Scale = 3,
}

/// <summary>
/// Kind of pointer device.
/// </summary>
public enum FlutterPointerDeviceKind
{
    /// <summary>
    /// A mouse pointer.
    /// </summary>
    Mouse = 0,
    
    /// <summary>
    /// A touch pointer.
    /// </summary>
    Touch = 1,
    
    /// <summary>
    /// A stylus pointer.
    /// </summary>
    Stylus = 2,
    
    /// <summary>
    /// An inverted stylus (eraser end).
    /// </summary>
    InvertedStylus = 3,
    
    /// <summary>
    /// A trackpad pointer.
    /// </summary>
    Trackpad = 4,
    
    /// <summary>
    /// Unknown device kind.
    /// </summary>
    Unknown = 5,
}

/// <summary>
/// Mouse button flags.
/// </summary>
[Flags]
public enum FlutterPointerButtons : long
{
    /// <summary>
    /// No buttons pressed.
    /// </summary>
    None = 0,
    
    /// <summary>
    /// Primary button (usually left mouse button).
    /// </summary>
    Primary = 1 << 0,
    
    /// <summary>
    /// Secondary button (usually right mouse button).
    /// </summary>
    Secondary = 1 << 1,
    
    /// <summary>
    /// Middle button.
    /// </summary>
    Middle = 1 << 2,
    
    /// <summary>
    /// Back button.
    /// </summary>
    Back = 1 << 3,
    
    /// <summary>
    /// Forward button.
    /// </summary>
    Forward = 1 << 4,
}
