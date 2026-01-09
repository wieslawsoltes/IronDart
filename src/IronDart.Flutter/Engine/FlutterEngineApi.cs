using System.Runtime.InteropServices;

namespace IronDart.Flutter.Engine;

/// <summary>
/// P/Invoke bindings to the Flutter engine native library.
/// </summary>
public static class FlutterEngineApi
{
    /// <summary>
    /// Name of the Flutter engine library (varies by platform).
    /// </summary>
    public const string LibraryName = "flutter_engine";
    
    /// <summary>
    /// Gets the current library version.
    /// </summary>
    [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
    public static extern nuint FlutterEngineGetCurrentTime();
    
    /// <summary>
    /// Runs the Flutter engine with the given configuration and arguments.
    /// </summary>
    /// <param name="config">Renderer configuration.</param>
    /// <param name="args">Project arguments.</param>
    /// <param name="userData">User data passed to callbacks.</param>
    /// <param name="engine">Output engine handle.</param>
    /// <returns>Result code.</returns>
    [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
    public static extern FlutterEngineResult FlutterEngineRun(
        nuint version,
        ref FlutterRendererConfig config,
        ref FlutterProjectArgs args,
        IntPtr userData,
        out IntPtr engine);
    
    /// <summary>
    /// Shuts down the Flutter engine.
    /// </summary>
    /// <param name="engine">Engine handle.</param>
    /// <returns>Result code.</returns>
    [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
    public static extern FlutterEngineResult FlutterEngineShutdown(IntPtr engine);
    
    /// <summary>
    /// Initializes the Flutter engine (without running).
    /// </summary>
    [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
    public static extern FlutterEngineResult FlutterEngineInitialize(
        nuint version,
        ref FlutterRendererConfig config,
        ref FlutterProjectArgs args,
        IntPtr userData,
        out IntPtr engine);
    
    /// <summary>
    /// Deinitializes the Flutter engine.
    /// </summary>
    [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
    public static extern FlutterEngineResult FlutterEngineDeinitialize(IntPtr engine);
    
    /// <summary>
    /// Runs an already initialized engine.
    /// </summary>
    [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
    public static extern FlutterEngineResult FlutterEngineRunInitialized(IntPtr engine);
    
    /// <summary>
    /// Sends a window metrics event to the engine.
    /// </summary>
    /// <param name="engine">Engine handle.</param>
    /// <param name="event_">Window metrics event.</param>
    /// <returns>Result code.</returns>
    [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
    public static extern FlutterEngineResult FlutterEngineSendWindowMetricsEvent(
        IntPtr engine,
        ref FlutterWindowMetricsEvent event_);
    
    /// <summary>
    /// Sends pointer events to the engine.
    /// </summary>
    /// <param name="engine">Engine handle.</param>
    /// <param name="events">Array of pointer events.</param>
    /// <param name="eventsCount">Number of events.</param>
    /// <returns>Result code.</returns>
    [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
    public static extern FlutterEngineResult FlutterEngineSendPointerEvent(
        IntPtr engine,
        FlutterPointerEvent[] events,
        nuint eventsCount);
    
    /// <summary>
    /// Sends a single pointer event to the engine.
    /// </summary>
    [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
    public static extern FlutterEngineResult FlutterEngineSendPointerEvent(
        IntPtr engine,
        ref FlutterPointerEvent event_,
        nuint eventsCount);
    
    /// <summary>
    /// Sends a key event to the engine.
    /// </summary>
    /// <param name="engine">Engine handle.</param>
    /// <param name="event_">Key event.</param>
    /// <param name="callback">Response callback (optional).</param>
    /// <param name="userData">User data for callback.</param>
    /// <returns>Result code.</returns>
    [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
    public static extern FlutterEngineResult FlutterEngineSendKeyEvent(
        IntPtr engine,
        ref FlutterKeyEvent event_,
        FlutterKeyEventCallback? callback,
        IntPtr userData);
    
    /// <summary>
    /// Sends a platform message to the engine.
    /// </summary>
    /// <param name="engine">Engine handle.</param>
    /// <param name="message">Platform message.</param>
    /// <returns>Result code.</returns>
    [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
    public static extern FlutterEngineResult FlutterEngineSendPlatformMessage(
        IntPtr engine,
        ref FlutterPlatformMessage message);
    
    /// <summary>
    /// Sends a platform message response.
    /// </summary>
    /// <param name="engine">Engine handle.</param>
    /// <param name="handle">Response handle from the incoming message.</param>
    /// <param name="data">Response data pointer.</param>
    /// <param name="dataLength">Response data length.</param>
    /// <returns>Result code.</returns>
    [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
    public static extern FlutterEngineResult FlutterEngineSendPlatformMessageResponse(
        IntPtr engine,
        IntPtr handle,
        IntPtr data,
        nuint dataLength);
    
    /// <summary>
    /// Runs a task on the platform thread.
    /// </summary>
    [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
    public static extern FlutterEngineResult FlutterEngineRunTask(
        IntPtr engine,
        ref FlutterTask task);
    
    /// <summary>
    /// Updates locales.
    /// </summary>
    [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
    public static extern FlutterEngineResult FlutterEngineUpdateLocales(
        IntPtr engine,
        IntPtr locales,
        nuint localesCount);
    
    /// <summary>
    /// Updates the accessibility features.
    /// </summary>
    [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
    public static extern FlutterEngineResult FlutterEngineUpdateAccessibilityFeatures(
        IntPtr engine,
        FlutterAccessibilityFeature features);
    
    /// <summary>
    /// Dispatches a semantics action.
    /// </summary>
    [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
    public static extern FlutterEngineResult FlutterEngineDispatchSemanticsAction(
        IntPtr engine,
        ulong nodeId,
        FlutterSemanticsAction action,
        IntPtr data,
        nuint dataLength);
    
    /// <summary>
    /// Notifies the engine to schedule a frame.
    /// </summary>
    [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
    public static extern FlutterEngineResult FlutterEngineScheduleFrame(IntPtr engine);
    
    /// <summary>
    /// Sets the next frame callback.
    /// </summary>
    [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
    public static extern FlutterEngineResult FlutterEngineSetNextFrameCallback(
        IntPtr engine,
        FlutterVoidCallback callback,
        IntPtr userData);
    
    /// <summary>
    /// Registers an external texture with the engine.
    /// </summary>
    [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
    public static extern FlutterEngineResult FlutterEngineRegisterExternalTexture(
        IntPtr engine,
        long textureId);
    
    /// <summary>
    /// Unregisters an external texture.
    /// </summary>
    [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
    public static extern FlutterEngineResult FlutterEngineUnregisterExternalTexture(
        IntPtr engine,
        long textureId);
    
    /// <summary>
    /// Marks an external texture as having new content.
    /// </summary>
    [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
    public static extern FlutterEngineResult FlutterEngineMarkExternalTextureFrameAvailable(
        IntPtr engine,
        long textureId);
    
    /// <summary>
    /// Notifies the engine of a vsync event.
    /// </summary>
    [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
    public static extern FlutterEngineResult FlutterEngineOnVsync(
        IntPtr engine,
        nuint baton,
        ulong frameStartTimeNanos,
        ulong frameTargetTimeNanos);
    
    /// <summary>
    /// Reloads system fonts.
    /// </summary>
    [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
    public static extern FlutterEngineResult FlutterEngineReloadSystemFonts(IntPtr engine);
    
    /// <summary>
    /// Posts a callback to the render thread.
    /// </summary>
    [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
    public static extern FlutterEngineResult FlutterEnginePostRenderThreadTask(
        IntPtr engine,
        FlutterVoidCallback callback,
        IntPtr userData);
    
    /// <summary>
    /// Gets the current embedder API version.
    /// </summary>
    [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
    public static extern nuint FlutterEngineGetEmbedderSize();
    
    /// <summary>
    /// Creates an AOT data from an ELF snapshot.
    /// </summary>
    [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
    public static extern FlutterEngineResult FlutterEngineCreateAOTData(
        ref FlutterEngineAOTDataSource source,
        out IntPtr aotData);
    
    /// <summary>
    /// Collects AOT data.
    /// </summary>
    [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
    public static extern FlutterEngineResult FlutterEngineCollectAOTData(IntPtr aotData);
    
    /// <summary>
    /// Posts a task to the platform thread.
    /// </summary>
    [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
    public static extern FlutterEngineResult FlutterEnginePostCallbackOnAllNativeThreads(
        IntPtr engine,
        FlutterNativeThreadCallback callback,
        IntPtr userData);
    
    /// <summary>
    /// Notifies that low memory condition occurred.
    /// </summary>
    [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
    public static extern FlutterEngineResult FlutterEngineNotifyLowMemoryWarning(IntPtr engine);
    
    /// <summary>
    /// Embedder API version constant.
    /// </summary>
    public const nuint FLUTTER_ENGINE_VERSION = 1;
}

/// <summary>
/// Flutter task structure.
/// </summary>
[StructLayout(LayoutKind.Sequential)]
public struct FlutterTask
{
    /// <summary>
    /// Task runner (from custom task runners).
    /// </summary>
    public IntPtr Runner;
    
    /// <summary>
    /// Task identifier.
    /// </summary>
    public ulong Task;
}

/// <summary>
/// Accessibility features flags.
/// </summary>
[Flags]
public enum FlutterAccessibilityFeature
{
    /// <summary>
    /// No features enabled.
    /// </summary>
    None = 0,
    
    /// <summary>
    /// Accessible navigation enabled.
    /// </summary>
    AccessibleNavigation = 1 << 0,
    
    /// <summary>
    /// Invert colors.
    /// </summary>
    InvertColors = 1 << 1,
    
    /// <summary>
    /// Disable animations.
    /// </summary>
    DisableAnimations = 1 << 2,
    
    /// <summary>
    /// Bold text.
    /// </summary>
    BoldText = 1 << 3,
    
    /// <summary>
    /// Reduce motion.
    /// </summary>
    ReduceMotion = 1 << 4,
    
    /// <summary>
    /// High contrast.
    /// </summary>
    HighContrast = 1 << 5,
    
    /// <summary>
    /// On/off switch labels.
    /// </summary>
    OnOffSwitchLabels = 1 << 6,
}

/// <summary>
/// Semantics actions.
/// </summary>
[Flags]
public enum FlutterSemanticsAction
{
    /// <summary>
    /// No action.
    /// </summary>
    None = 0,
    
    /// <summary>
    /// Tap action.
    /// </summary>
    Tap = 1 << 0,
    
    /// <summary>
    /// Long press action.
    /// </summary>
    LongPress = 1 << 1,
    
    /// <summary>
    /// Scroll left.
    /// </summary>
    ScrollLeft = 1 << 2,
    
    /// <summary>
    /// Scroll right.
    /// </summary>
    ScrollRight = 1 << 3,
    
    /// <summary>
    /// Scroll up.
    /// </summary>
    ScrollUp = 1 << 4,
    
    /// <summary>
    /// Scroll down.
    /// </summary>
    ScrollDown = 1 << 5,
    
    /// <summary>
    /// Increase.
    /// </summary>
    Increase = 1 << 6,
    
    /// <summary>
    /// Decrease.
    /// </summary>
    Decrease = 1 << 7,
    
    /// <summary>
    /// Show on screen.
    /// </summary>
    ShowOnScreen = 1 << 8,
    
    /// <summary>
    /// Move cursor forward by character.
    /// </summary>
    MoveCursorForwardByCharacter = 1 << 9,
    
    /// <summary>
    /// Move cursor backward by character.
    /// </summary>
    MoveCursorBackwardByCharacter = 1 << 10,
}

/// <summary>
/// AOT data source.
/// </summary>
[StructLayout(LayoutKind.Sequential)]
public struct FlutterEngineAOTDataSource
{
    /// <summary>
    /// The type of AOT data source.
    /// </summary>
    public FlutterEngineAOTDataSourceType Type;
    
    /// <summary>
    /// Path to the ELF snapshot.
    /// </summary>
    public IntPtr ElfPath;
}

/// <summary>
/// Type of AOT data source.
/// </summary>
public enum FlutterEngineAOTDataSourceType
{
    /// <summary>
    /// ELF snapshot.
    /// </summary>
    Elf = 0,
}

/// <summary>
/// Void callback delegate.
/// </summary>
/// <param name="userData">User data pointer.</param>
[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
public delegate void FlutterVoidCallback(IntPtr userData);

/// <summary>
/// Native thread callback delegate.
/// </summary>
/// <param name="threadType">Type of thread.</param>
/// <param name="userData">User data pointer.</param>
[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
public delegate void FlutterNativeThreadCallback(FlutterNativeThreadType threadType, IntPtr userData);

/// <summary>
/// Type of native thread.
/// </summary>
public enum FlutterNativeThreadType
{
    /// <summary>
    /// Platform thread.
    /// </summary>
    Platform = 0,
    
    /// <summary>
    /// Render thread.
    /// </summary>
    Render = 1,
    
    /// <summary>
    /// UI thread.
    /// </summary>
    UI = 2,
    
    /// <summary>
    /// Worker thread.
    /// </summary>
    Worker = 3,
}
