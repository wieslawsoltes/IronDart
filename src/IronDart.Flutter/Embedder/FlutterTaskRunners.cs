using System.Runtime.InteropServices;

namespace IronDart.Flutter.Embedder;

/// <summary>
/// Custom task runners for the Flutter engine.
/// </summary>
[StructLayout(LayoutKind.Sequential)]
public struct FlutterTaskRunnerDescription
{
    /// <summary>
    /// Size of this struct for versioning.
    /// </summary>
    public nuint StructSize;
    
    /// <summary>
    /// User data passed to callbacks.
    /// </summary>
    public IntPtr UserData;
    
    /// <summary>
    /// Whether this task runner runs tasks on the current thread.
    /// </summary>
    [MarshalAs(UnmanagedType.I1)]
    public bool RunsTaskOnCurrentThread;
    
    /// <summary>
    /// Identifier for this task runner.
    /// </summary>
    public nuint Identifier;
    
    /// <summary>
    /// Callback to post a task to this runner.
    /// </summary>
    public IntPtr PostTaskCallback;
}

/// <summary>
/// Custom task runners configuration.
/// </summary>
[StructLayout(LayoutKind.Sequential)]
public struct FlutterCustomTaskRunners
{
    /// <summary>
    /// Size of this struct for versioning.
    /// </summary>
    public nuint StructSize;
    
    /// <summary>
    /// The platform task runner.
    /// </summary>
    public IntPtr PlatformTaskRunner;
    
    /// <summary>
    /// The render task runner.
    /// </summary>
    public IntPtr RenderTaskRunner;
    
    /// <summary>
    /// The UI thread task runner.
    /// </summary>
    public IntPtr ThreadPrioritySetterCallback;
}

/// <summary>
/// Callback for posting tasks to a task runner.
/// </summary>
/// <param name="task">The task to post.</param>
/// <param name="targetTimeNanos">Target time for the task in nanoseconds.</param>
/// <param name="userData">User data pointer.</param>
[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
public delegate void FlutterTaskRunnerPostTaskCallback(
    FlutterEngineTask task,
    ulong targetTimeNanos,
    IntPtr userData);

/// <summary>
/// A task from the Flutter engine.
/// </summary>
[StructLayout(LayoutKind.Sequential)]
public struct FlutterEngineTask
{
    /// <summary>
    /// The task runner this task belongs to.
    /// </summary>
    public IntPtr Runner;
    
    /// <summary>
    /// The task ID.
    /// </summary>
    public ulong Task;
}

/// <summary>
/// Callback for checking if current thread is the task runner thread.
/// </summary>
/// <param name="userData">User data pointer.</param>
/// <returns>True if on the task runner thread.</returns>
[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
public delegate bool FlutterTaskRunnerRunsTaskOnCurrentThreadCallback(IntPtr userData);
