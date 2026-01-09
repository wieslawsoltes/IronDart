using System.Runtime.InteropServices;

namespace IronDart.Flutter.Engine;

/// <summary>
/// Project arguments for initializing the Flutter engine.
/// </summary>
[StructLayout(LayoutKind.Sequential)]
public struct FlutterProjectArgs
{
    /// <summary>
    /// Size of this struct for versioning.
    /// </summary>
    public nuint StructSize;
    
    /// <summary>
    /// Path to the Flutter assets directory (flutter_assets).
    /// </summary>
    public IntPtr AssetsPath;
    
    /// <summary>
    /// Path to the main.dart entrypoint (typically empty for AOT).
    /// </summary>
    public IntPtr MainPath;
    
    /// <summary>
    /// Path to deprecated packages file (use .dart_tool/package_config.json instead).
    /// </summary>
    public IntPtr PackagesPath;
    
    /// <summary>
    /// Path to the ICU data file (icudtl.dat).
    /// </summary>
    public IntPtr IcuDataPath;
    
    /// <summary>
    /// Number of command line arguments.
    /// </summary>
    public int CommandLineArgc;
    
    /// <summary>
    /// Command line arguments.
    /// </summary>
    public IntPtr CommandLineArgv;
    
    /// <summary>
    /// Callback invoked when platform messages are received.
    /// </summary>
    public IntPtr PlatformMessageCallback;
    
    /// <summary>
    /// Path to the VM snapshot data.
    /// </summary>
    public IntPtr VmSnapshotData;
    
    /// <summary>
    /// Size of the VM snapshot data.
    /// </summary>
    public nuint VmSnapshotDataSize;
    
    /// <summary>
    /// Path to the VM snapshot instructions.
    /// </summary>
    public IntPtr VmSnapshotInstructions;
    
    /// <summary>
    /// Size of the VM snapshot instructions.
    /// </summary>
    public nuint VmSnapshotInstructionsSize;
    
    /// <summary>
    /// Path to the isolate snapshot data.
    /// </summary>
    public IntPtr IsolateSnapshotData;
    
    /// <summary>
    /// Size of the isolate snapshot data.
    /// </summary>
    public nuint IsolateSnapshotDataSize;
    
    /// <summary>
    /// Path to the isolate snapshot instructions.
    /// </summary>
    public IntPtr IsolateSnapshotInstructions;
    
    /// <summary>
    /// Size of the isolate snapshot instructions.
    /// </summary>
    public nuint IsolateSnapshotInstructionsSize;
    
    /// <summary>
    /// Callback for root isolate creation.
    /// </summary>
    public IntPtr RootIsolateCreateCallback;
    
    /// <summary>
    /// Callback to update the semantics.
    /// </summary>
    public IntPtr UpdateSemanticsNodeCallback;
    
    /// <summary>
    /// Callback to update the semantics (newer version).
    /// </summary>
    public IntPtr UpdateSemanticsCallback;
    
    /// <summary>
    /// Custom task runners.
    /// </summary>
    public IntPtr CustomTaskRunners;
    
    /// <summary>
    /// Whether to shut down all isolates on root isolate exit.
    /// </summary>
    [MarshalAs(UnmanagedType.I1)]
    public bool ShutdownOnRootIsolateExit;
    
    /// <summary>
    /// Compositor for external textures.
    /// </summary>
    public IntPtr Compositor;
    
    /// <summary>
    /// Dart entrypoint (function name).
    /// </summary>
    public IntPtr DartEntrypoint;
    
    /// <summary>
    /// Number of Dart entrypoint arguments.
    /// </summary>
    public int DartEntrypointArgc;
    
    /// <summary>
    /// Dart entrypoint arguments.
    /// </summary>
    public IntPtr DartEntrypointArgv;
    
    /// <summary>
    /// AOT loading unit callback.
    /// </summary>
    public IntPtr AotLoadingUnitMappingCallback;
    
    /// <summary>
    /// Log tag for filtering Flutter logs.
    /// </summary>
    public IntPtr LogTag;
    
    /// <summary>
    /// Log message callback.
    /// </summary>
    public IntPtr LogMessageCallback;
    
    /// <summary>
    /// Callback for computing the locale.
    /// </summary>
    public IntPtr ComputePlatformResolvedLocaleCallback;
    
    /// <summary>
    /// Vsync callback.
    /// </summary>
    public IntPtr VsyncCallback;
    
    /// <summary>
    /// On-pre-engine-restart callback.
    /// </summary>
    public IntPtr OnPreEngineRestartCallback;
    
    /// <summary>
    /// Channel update callback.
    /// </summary>
    public IntPtr ChannelUpdateCallback;
    
    /// <summary>
    /// Path to the Dart native assets.
    /// </summary>
    public IntPtr DartOldGenHeapSize;
    
    /// <summary>
    /// Path to the ELF snapshot.
    /// </summary>
    public IntPtr ElfSnapshotPath;
}

/// <summary>
/// Platform message received from the Flutter framework.
/// </summary>
[StructLayout(LayoutKind.Sequential)]
public struct FlutterPlatformMessage
{
    /// <summary>
    /// Size of this struct for versioning.
    /// </summary>
    public nuint StructSize;
    
    /// <summary>
    /// Name of the channel.
    /// </summary>
    public IntPtr Channel;
    
    /// <summary>
    /// Pointer to the message data.
    /// </summary>
    public IntPtr Message;
    
    /// <summary>
    /// Size of the message data.
    /// </summary>
    public nuint MessageSize;
    
    /// <summary>
    /// Response handle for sending a response.
    /// </summary>
    public IntPtr ResponseHandle;
}

/// <summary>
/// Callback delegate for platform messages.
/// </summary>
/// <param name="message">The received platform message.</param>
/// <param name="userData">User data pointer.</param>
[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
public delegate void FlutterPlatformMessageCallback(
    ref FlutterPlatformMessage message,
    IntPtr userData);

/// <summary>
/// Callback delegate for platform message response.
/// </summary>
/// <param name="data">Response data pointer.</param>
/// <param name="size">Response data size.</param>
/// <param name="userData">User data pointer.</param>
[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
public delegate void FlutterDataCallback(
    IntPtr data,
    nuint size,
    IntPtr userData);
