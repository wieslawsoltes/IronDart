using System.Runtime.InteropServices;

namespace IronDart.Flutter.Engine;

/// <summary>
/// Renderer configuration for the Flutter engine.
/// </summary>
[StructLayout(LayoutKind.Sequential)]
public struct FlutterRendererConfig
{
    /// <summary>
    /// The type of renderer (OpenGL, Software, Metal, Vulkan).
    /// </summary>
    public FlutterRendererType Type;
    
    /// <summary>
    /// Union of renderer-specific configurations.
    /// </summary>
    public FlutterRendererUnion Config;
}

/// <summary>
/// Type of renderer used by the Flutter engine.
/// </summary>
public enum FlutterRendererType
{
    /// <summary>
    /// OpenGL renderer.
    /// </summary>
    OpenGL = 0,
    
    /// <summary>
    /// Software renderer (CPU-based).
    /// </summary>
    Software = 1,
    
    /// <summary>
    /// Metal renderer (macOS/iOS).
    /// </summary>
    Metal = 2,
    
    /// <summary>
    /// Vulkan renderer.
    /// </summary>
    Vulkan = 3,
}

/// <summary>
/// Union type for renderer-specific configurations.
/// </summary>
[StructLayout(LayoutKind.Explicit)]
public struct FlutterRendererUnion
{
    /// <summary>
    /// OpenGL renderer configuration.
    /// </summary>
    [FieldOffset(0)]
    public FlutterOpenGLRendererConfig OpenGL;
    
    /// <summary>
    /// Software renderer configuration.
    /// </summary>
    [FieldOffset(0)]
    public FlutterSoftwareRendererConfig Software;
}

/// <summary>
/// OpenGL renderer configuration.
/// </summary>
[StructLayout(LayoutKind.Sequential)]
public struct FlutterOpenGLRendererConfig
{
    /// <summary>
    /// Size of this struct for versioning.
    /// </summary>
    public nuint StructSize;
    
    /// <summary>
    /// Callback to make the OpenGL context current on the render thread.
    /// </summary>
    public IntPtr MakeCurrentCallback;
    
    /// <summary>
    /// Callback to clear the current OpenGL context.
    /// </summary>
    public IntPtr ClearCurrentCallback;
    
    /// <summary>
    /// Callback to present the rendered surface.
    /// </summary>
    public IntPtr PresentCallback;
    
    /// <summary>
    /// Callback to get the FBO ID.
    /// </summary>
    public IntPtr FboCallback;
    
    /// <summary>
    /// Callback to make the resource context current.
    /// </summary>
    public IntPtr MakeResourceCurrentCallback;
    
    /// <summary>
    /// Whether the FBO resets after each frame.
    /// </summary>
    [MarshalAs(UnmanagedType.I1)]
    public bool FboResetAfterPresent;
    
    /// <summary>
    /// Callback to get the surface transformation.
    /// </summary>
    public IntPtr SurfaceTransformationCallback;
    
    /// <summary>
    /// Callback to resolve OpenGL proc addresses.
    /// </summary>
    public IntPtr GlProcResolver;
    
    /// <summary>
    /// Callback to get the external texture GL.
    /// </summary>
    public IntPtr GlExternalTextureFrameCallback;
}

/// <summary>
/// Software renderer configuration.
/// </summary>
[StructLayout(LayoutKind.Sequential)]
public struct FlutterSoftwareRendererConfig
{
    /// <summary>
    /// Size of this struct for versioning.
    /// </summary>
    public nuint StructSize;
    
    /// <summary>
    /// Callback to present the software-rendered surface.
    /// </summary>
    public IntPtr SurfacePresentCallback;
}

/// <summary>
/// Callback delegate for making OpenGL context current.
/// </summary>
/// <param name="userData">User data pointer.</param>
/// <returns>True if successful.</returns>
[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
public delegate bool FlutterBoolCallback(IntPtr userData);

/// <summary>
/// Callback delegate for presenting OpenGL surface.
/// </summary>
/// <param name="userData">User data pointer.</param>
/// <returns>True if successful.</returns>
[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
public delegate bool FlutterPresentCallback(IntPtr userData);

/// <summary>
/// Callback delegate for getting FBO ID.
/// </summary>
/// <param name="userData">User data pointer.</param>
/// <returns>The FBO ID.</returns>
[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
public delegate uint FlutterFboCallback(IntPtr userData);

/// <summary>
/// Callback delegate for resolving OpenGL proc addresses.
/// </summary>
/// <param name="userData">User data pointer.</param>
/// <param name="procName">Name of the GL procedure.</param>
/// <returns>Pointer to the GL procedure.</returns>
[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
public delegate IntPtr FlutterGlProcResolver(IntPtr userData, [MarshalAs(UnmanagedType.LPUTF8Str)] string procName);

/// <summary>
/// Callback delegate for presenting software-rendered surface.
/// </summary>
/// <param name="userData">User data pointer.</param>
/// <param name="allocation">Pointer to the pixel buffer.</param>
/// <param name="rowBytes">Number of bytes per row.</param>
/// <param name="height">Height of the surface.</param>
/// <returns>True if successful.</returns>
[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
public delegate bool FlutterSoftwareSurfacePresentCallback(
    IntPtr userData,
    IntPtr allocation,
    nuint rowBytes,
    nuint height);
