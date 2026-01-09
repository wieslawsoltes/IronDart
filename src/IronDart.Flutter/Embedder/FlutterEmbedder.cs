using System.Runtime.InteropServices;
using IronDart.Flutter.Engine;

namespace IronDart.Flutter.Embedder;

/// <summary>
/// Options for initializing the Flutter embedder.
/// </summary>
public sealed class FlutterEmbedderOptions
{
    /// <summary>
    /// Path to the Flutter assets directory (flutter_assets).
    /// </summary>
    public required string AssetsPath { get; init; }
    
    /// <summary>
    /// Path to the ICU data file (icudtl.dat).
    /// </summary>
    public required string IcuDataPath { get; init; }
    
    /// <summary>
    /// Path to the AOT library (app.so/app_elf_snapshot.so).
    /// </summary>
    public string? AotLibraryPath { get; init; }
    
    /// <summary>
    /// Initial window width in physical pixels.
    /// </summary>
    public int InitialWidth { get; init; } = 800;
    
    /// <summary>
    /// Initial window height in physical pixels.
    /// </summary>
    public int InitialHeight { get; init; } = 600;
    
    /// <summary>
    /// Device pixel ratio (DPI scale factor).
    /// </summary>
    public double PixelRatio { get; init; } = 1.0;
    
    /// <summary>
    /// Whether to use the software renderer.
    /// </summary>
    public bool UseSoftwareRenderer { get; init; }
    
    /// <summary>
    /// Dart entrypoint function name (defaults to "main").
    /// </summary>
    public string DartEntrypoint { get; init; } = "main";
    
    /// <summary>
    /// Command line arguments passed to Dart.
    /// </summary>
    public string[]? DartArgs { get; init; }
    
    /// <summary>
    /// Log tag for filtering Flutter logs.
    /// </summary>
    public string? LogTag { get; init; }
}

/// <summary>
/// .NET embedder that hosts the Flutter engine.
/// </summary>
public sealed class FlutterEmbedder : IDisposable
{
    private IntPtr _engine;
    private IntPtr _aotData;
    private bool _disposed;
    
    private GCHandle _userDataHandle;
    private GCHandle _platformMessageCallbackHandle;
    private IntPtr _assetsPathPtr;
    private IntPtr _icuDataPathPtr;
    private IntPtr _entrypointPtr;
    private IntPtr _aotPathPtr;
    
    private readonly FlutterEmbedderOptions _options;
    private readonly List<Action<FlutterPlatformMessage>> _messageHandlers = new();
    
    // Software renderer callback
    private FlutterSoftwareSurfacePresentCallback? _surfacePresentCallback;
    private GCHandle _surfacePresentCallbackHandle;
    
    /// <summary>
    /// Gets whether the engine is currently running.
    /// </summary>
    public bool IsRunning => _engine != IntPtr.Zero;
    
    /// <summary>
    /// Event raised when a platform message is received.
    /// </summary>
    public event Action<string, byte[]>? PlatformMessageReceived;
    
    /// <summary>
    /// Event raised when a software frame is ready for presentation.
    /// </summary>
    public event Action<IntPtr, int, int, int>? SoftwareFrameReady;
    
    /// <summary>
    /// Creates a new Flutter embedder with the specified options.
    /// </summary>
    public FlutterEmbedder(FlutterEmbedderOptions options)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));
    }
    
    /// <summary>
    /// Initializes and runs the Flutter engine.
    /// </summary>
    public void Run()
    {
        if (_engine != IntPtr.Zero)
            throw new InvalidOperationException("Engine is already running");
        
        // Allocate strings
        _assetsPathPtr = Marshal.StringToHGlobalAnsi(_options.AssetsPath);
        _icuDataPathPtr = Marshal.StringToHGlobalAnsi(_options.IcuDataPath);
        _entrypointPtr = Marshal.StringToHGlobalAnsi(_options.DartEntrypoint);
        
        // Set up user data
        _userDataHandle = GCHandle.Alloc(this);
        var userData = GCHandle.ToIntPtr(_userDataHandle);
        
        // Create renderer config
        var rendererConfig = CreateRendererConfig();
        
        // Create project args
        var projectArgs = CreateProjectArgs();
        
        // Load AOT data if specified
        if (!string.IsNullOrEmpty(_options.AotLibraryPath))
        {
            LoadAotData(_options.AotLibraryPath);
        }
        
        // Run the engine
        var result = FlutterEngineApi.FlutterEngineRun(
            FlutterEngineApi.FLUTTER_ENGINE_VERSION,
            ref rendererConfig,
            ref projectArgs,
            userData,
            out _engine);
        
        if (result != FlutterEngineResult.Success)
        {
            Cleanup();
            throw new InvalidOperationException($"Failed to start Flutter engine: {result}");
        }
        
        // Send initial window metrics
        SendWindowMetrics(_options.InitialWidth, _options.InitialHeight, _options.PixelRatio);
    }
    
    /// <summary>
    /// Shuts down the Flutter engine.
    /// </summary>
    public void Shutdown()
    {
        if (_engine == IntPtr.Zero)
            return;
        
        var result = FlutterEngineApi.FlutterEngineShutdown(_engine);
        _engine = IntPtr.Zero;
        
        Cleanup();
        
        if (result != FlutterEngineResult.Success)
        {
            throw new InvalidOperationException($"Failed to shutdown Flutter engine: {result}");
        }
    }
    
    /// <summary>
    /// Sends a window metrics event to update the engine about window size.
    /// </summary>
    public void SendWindowMetrics(int width, int height, double pixelRatio, long viewId = 0)
    {
        if (_engine == IntPtr.Zero)
            return;
        
        var metrics = FlutterWindowMetricsEvent.Create(width, height, pixelRatio, viewId);
        FlutterEngineApi.FlutterEngineSendWindowMetricsEvent(_engine, ref metrics);
    }
    
    /// <summary>
    /// Sends a pointer event to the engine.
    /// </summary>
    public void SendPointerEvent(FlutterPointerEvent pointerEvent)
    {
        if (_engine == IntPtr.Zero)
            return;
        
        FlutterEngineApi.FlutterEngineSendPointerEvent(_engine, ref pointerEvent, 1);
    }
    
    /// <summary>
    /// Sends a pointer down event.
    /// </summary>
    public void SendPointerDown(double x, double y, FlutterPointerButtons buttons = FlutterPointerButtons.Primary)
    {
        var evt = FlutterPointerEvent.Create(FlutterPointerPhase.Down, x, y, buttons: (long)buttons);
        SendPointerEvent(evt);
    }
    
    /// <summary>
    /// Sends a pointer up event.
    /// </summary>
    public void SendPointerUp(double x, double y, FlutterPointerButtons buttons = FlutterPointerButtons.None)
    {
        var evt = FlutterPointerEvent.Create(FlutterPointerPhase.Up, x, y, buttons: (long)buttons);
        SendPointerEvent(evt);
    }
    
    /// <summary>
    /// Sends a pointer move event.
    /// </summary>
    public void SendPointerMove(double x, double y, FlutterPointerButtons buttons = FlutterPointerButtons.Primary)
    {
        var evt = FlutterPointerEvent.Create(FlutterPointerPhase.Move, x, y, buttons: (long)buttons);
        SendPointerEvent(evt);
    }
    
    /// <summary>
    /// Sends a pointer hover event (no buttons pressed).
    /// </summary>
    public void SendPointerHover(double x, double y)
    {
        var evt = FlutterPointerEvent.Create(FlutterPointerPhase.Hover, x, y);
        SendPointerEvent(evt);
    }
    
    /// <summary>
    /// Sends a scroll event.
    /// </summary>
    public void SendScroll(double x, double y, double deltaX, double deltaY)
    {
        var evt = FlutterPointerEvent.CreateScroll(x, y, deltaX, deltaY);
        SendPointerEvent(evt);
    }
    
    /// <summary>
    /// Sends a key event to the engine.
    /// </summary>
    public void SendKeyEvent(FlutterKeyEvent keyEvent, Action<bool>? callback = null)
    {
        if (_engine == IntPtr.Zero)
            return;
        
        FlutterKeyEventCallback? nativeCallback = null;
        if (callback != null)
        {
            nativeCallback = (handled, _) => callback(handled);
        }
        
        FlutterEngineApi.FlutterEngineSendKeyEvent(_engine, ref keyEvent, nativeCallback, IntPtr.Zero);
    }
    
    /// <summary>
    /// Sends a platform message to a channel.
    /// </summary>
    public void SendPlatformMessage(string channel, byte[] message)
    {
        if (_engine == IntPtr.Zero)
            return;
        
        var channelPtr = Marshal.StringToHGlobalAnsi(channel);
        var messagePtr = IntPtr.Zero;
        
        try
        {
            if (message.Length > 0)
            {
                messagePtr = Marshal.AllocHGlobal(message.Length);
                Marshal.Copy(message, 0, messagePtr, message.Length);
            }
            
            var platformMessage = new FlutterPlatformMessage
            {
                StructSize = (nuint)Marshal.SizeOf<FlutterPlatformMessage>(),
                Channel = channelPtr,
                Message = messagePtr,
                MessageSize = (nuint)message.Length,
                ResponseHandle = IntPtr.Zero,
            };
            
            FlutterEngineApi.FlutterEngineSendPlatformMessage(_engine, ref platformMessage);
        }
        finally
        {
            Marshal.FreeHGlobal(channelPtr);
            if (messagePtr != IntPtr.Zero)
                Marshal.FreeHGlobal(messagePtr);
        }
    }
    
    /// <summary>
    /// Schedules a frame to be rendered.
    /// </summary>
    public void ScheduleFrame()
    {
        if (_engine == IntPtr.Zero)
            return;
        
        FlutterEngineApi.FlutterEngineScheduleFrame(_engine);
    }
    
    /// <summary>
    /// Notifies the engine of a vsync event.
    /// </summary>
    public void OnVsync(nuint baton, ulong frameStartNanos, ulong frameTargetNanos)
    {
        if (_engine == IntPtr.Zero)
            return;
        
        FlutterEngineApi.FlutterEngineOnVsync(_engine, baton, frameStartNanos, frameTargetNanos);
    }
    
    /// <summary>
    /// Reloads system fonts.
    /// </summary>
    public void ReloadSystemFonts()
    {
        if (_engine == IntPtr.Zero)
            return;
        
        FlutterEngineApi.FlutterEngineReloadSystemFonts(_engine);
    }
    
    /// <summary>
    /// Notifies the engine of a low memory warning.
    /// </summary>
    public void NotifyLowMemoryWarning()
    {
        if (_engine == IntPtr.Zero)
            return;
        
        FlutterEngineApi.FlutterEngineNotifyLowMemoryWarning(_engine);
    }
    
    private FlutterRendererConfig CreateRendererConfig()
    {
        if (_options.UseSoftwareRenderer)
        {
            _surfacePresentCallback = OnSoftwareSurfacePresent;
            _surfacePresentCallbackHandle = GCHandle.Alloc(_surfacePresentCallback);
            
            return new FlutterRendererConfig
            {
                Type = FlutterRendererType.Software,
                Config = new FlutterRendererUnion
                {
                    Software = new FlutterSoftwareRendererConfig
                    {
                        StructSize = (nuint)Marshal.SizeOf<FlutterSoftwareRendererConfig>(),
                        SurfacePresentCallback = Marshal.GetFunctionPointerForDelegate(_surfacePresentCallback),
                    }
                }
            };
        }
        else
        {
            // OpenGL renderer - callbacks should be set by the platform window
            return new FlutterRendererConfig
            {
                Type = FlutterRendererType.OpenGL,
                Config = new FlutterRendererUnion
                {
                    OpenGL = new FlutterOpenGLRendererConfig
                    {
                        StructSize = (nuint)Marshal.SizeOf<FlutterOpenGLRendererConfig>(),
                    }
                }
            };
        }
    }
    
    private FlutterProjectArgs CreateProjectArgs()
    {
        return new FlutterProjectArgs
        {
            StructSize = (nuint)Marshal.SizeOf<FlutterProjectArgs>(),
            AssetsPath = _assetsPathPtr,
            IcuDataPath = _icuDataPathPtr,
            DartEntrypoint = _entrypointPtr,
            CommandLineArgc = 0,
            CommandLineArgv = IntPtr.Zero,
        };
    }
    
    private void LoadAotData(string path)
    {
        _aotPathPtr = Marshal.StringToHGlobalAnsi(path);
        
        var source = new FlutterEngineAOTDataSource
        {
            Type = FlutterEngineAOTDataSourceType.Elf,
            ElfPath = _aotPathPtr,
        };
        
        var result = FlutterEngineApi.FlutterEngineCreateAOTData(ref source, out _aotData);
        if (result != FlutterEngineResult.Success)
        {
            throw new InvalidOperationException($"Failed to load AOT data: {result}");
        }
    }
    
    private bool OnSoftwareSurfacePresent(IntPtr userData, IntPtr allocation, nuint rowBytes, nuint height)
    {
        SoftwareFrameReady?.Invoke(allocation, (int)rowBytes, (int)height, _options.InitialWidth);
        return true;
    }
    
    private void Cleanup()
    {
        if (_userDataHandle.IsAllocated)
            _userDataHandle.Free();
        
        if (_platformMessageCallbackHandle.IsAllocated)
            _platformMessageCallbackHandle.Free();
        
        if (_surfacePresentCallbackHandle.IsAllocated)
            _surfacePresentCallbackHandle.Free();
        
        if (_assetsPathPtr != IntPtr.Zero)
        {
            Marshal.FreeHGlobal(_assetsPathPtr);
            _assetsPathPtr = IntPtr.Zero;
        }
        
        if (_icuDataPathPtr != IntPtr.Zero)
        {
            Marshal.FreeHGlobal(_icuDataPathPtr);
            _icuDataPathPtr = IntPtr.Zero;
        }
        
        if (_entrypointPtr != IntPtr.Zero)
        {
            Marshal.FreeHGlobal(_entrypointPtr);
            _entrypointPtr = IntPtr.Zero;
        }
        
        if (_aotPathPtr != IntPtr.Zero)
        {
            Marshal.FreeHGlobal(_aotPathPtr);
            _aotPathPtr = IntPtr.Zero;
        }
        
        if (_aotData != IntPtr.Zero)
        {
            FlutterEngineApi.FlutterEngineCollectAOTData(_aotData);
            _aotData = IntPtr.Zero;
        }
    }
    
    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
            return;
        
        _disposed = true;
        Shutdown();
    }
}
