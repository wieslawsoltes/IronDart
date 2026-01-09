using System.Runtime.InteropServices;

namespace IronDart.Flutter.Engine;

/// <summary>
/// Key event sent to the Flutter engine.
/// </summary>
[StructLayout(LayoutKind.Sequential)]
public struct FlutterKeyEvent
{
    /// <summary>
    /// Size of this struct for versioning.
    /// </summary>
    public nuint StructSize;
    
    /// <summary>
    /// Timestamp of the event in microseconds.
    /// </summary>
    public double Timestamp;
    
    /// <summary>
    /// Type of key event.
    /// </summary>
    public FlutterKeyEventType Type;
    
    /// <summary>
    /// Physical key code.
    /// </summary>
    public ulong Physical;
    
    /// <summary>
    /// Logical key code.
    /// </summary>
    public ulong Logical;
    
    /// <summary>
    /// Pointer to null-terminated UTF-8 character.
    /// </summary>
    public IntPtr Character;
    
    /// <summary>
    /// Whether this event should be synthesized.
    /// </summary>
    [MarshalAs(UnmanagedType.I1)]
    public bool Synthesized;
    
    /// <summary>
    /// Device type that generated this event.
    /// </summary>
    public FlutterKeyEventDeviceType DeviceType;
    
    /// <summary>
    /// Creates a key event.
    /// </summary>
    public static FlutterKeyEvent Create(
        FlutterKeyEventType type,
        ulong physical,
        ulong logical,
        string? character = null)
    {
        var timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() * 1000.0;
        return new FlutterKeyEvent
        {
            StructSize = (nuint)Marshal.SizeOf<FlutterKeyEvent>(),
            Timestamp = timestamp,
            Type = type,
            Physical = physical,
            Logical = logical,
            Character = character != null ? Marshal.StringToHGlobalAnsi(character) : IntPtr.Zero,
            Synthesized = false,
            DeviceType = FlutterKeyEventDeviceType.Keyboard,
        };
    }
}

/// <summary>
/// Type of key event.
/// </summary>
public enum FlutterKeyEventType
{
    /// <summary>
    /// A key was pressed.
    /// </summary>
    Down = 0,
    
    /// <summary>
    /// A key was released.
    /// </summary>
    Up = 1,
    
    /// <summary>
    /// A key repeat event.
    /// </summary>
    Repeat = 2,
}

/// <summary>
/// Type of device that generated the key event.
/// </summary>
public enum FlutterKeyEventDeviceType
{
    /// <summary>
    /// A keyboard device.
    /// </summary>
    Keyboard = 0,
    
    /// <summary>
    /// A directional pad.
    /// </summary>
    DirectionalPad = 1,
    
    /// <summary>
    /// A game controller.
    /// </summary>
    Gamepad = 2,
    
    /// <summary>
    /// A joystick.
    /// </summary>
    Joystick = 3,
    
    /// <summary>
    /// An HDMI device.
    /// </summary>
    Hdmi = 4,
}

/// <summary>
/// Callback delegate for key event responses.
/// </summary>
/// <param name="handled">Whether the event was handled.</param>
/// <param name="userData">User data pointer.</param>
[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
public delegate void FlutterKeyEventCallback(bool handled, IntPtr userData);
