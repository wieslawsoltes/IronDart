using IronDart.Flutter.Embedder;
using IronDart.Flutter.Engine;
using IronDart.Flutter.Window;

namespace FlutterEmbedderSample;

/// <summary>
/// Sample demonstrating how to embed a Flutter app in a .NET application.
/// 
/// Prerequisites:
/// 1. Build a Flutter app: flutter build bundle
/// 2. Copy flutter_engine library to output directory
/// 3. Copy icudtl.dat to output directory
/// 
/// Usage:
///   dotnet run -- /path/to/flutter_assets /path/to/icudtl.dat [/path/to/app.so]
/// </summary>
public class Program
{
    public static void Main(string[] args)
    {
        Console.WriteLine("Flutter Embedder Sample");
        Console.WriteLine("=======================");
        Console.WriteLine();

        if (args.Length < 2)
        {
            ShowUsage();
            return;
        }

        var assetsPath = args[0];
        var icuDataPath = args[1];
        var aotLibraryPath = args.Length > 2 ? args[2] : null;

        // Validate paths
        if (!Directory.Exists(assetsPath))
        {
            Console.WriteLine($"Error: Assets directory not found: {assetsPath}");
            return;
        }

        if (!File.Exists(icuDataPath))
        {
            Console.WriteLine($"Error: ICU data file not found: {icuDataPath}");
            return;
        }

        Console.WriteLine($"Starting Flutter app...");
        Console.WriteLine($"  Assets: {assetsPath}");
        Console.WriteLine($"  ICU Data: {icuDataPath}");
        if (aotLibraryPath != null)
            Console.WriteLine($"  AOT Library: {aotLibraryPath}");

        try
        {
            RunFlutterApp(assetsPath, icuDataPath, aotLibraryPath);
        }
        catch (DllNotFoundException ex)
        {
            Console.WriteLine();
            Console.WriteLine($"Error: Flutter engine library not found.");
            Console.WriteLine($"Make sure flutter_engine.dll (Windows), libflutter_engine.so (Linux),");
            Console.WriteLine($"or libflutter_engine.dylib (macOS) is in the application directory.");
            Console.WriteLine();
            Console.WriteLine($"Details: {ex.Message}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error: {ex.Message}");
        }
    }

    private static void ShowUsage()
    {
        Console.WriteLine("Usage: FlutterEmbedder <assets_path> <icu_data_path> [aot_library_path]");
        Console.WriteLine();
        Console.WriteLine("Arguments:");
        Console.WriteLine("  assets_path      Path to flutter_assets directory");
        Console.WriteLine("  icu_data_path    Path to icudtl.dat file");
        Console.WriteLine("  aot_library_path Optional path to AOT snapshot (app.so)");
        Console.WriteLine();
        Console.WriteLine("Example:");
        Console.WriteLine("  FlutterEmbedder ./build/flutter_assets ./icudtl.dat");
        Console.WriteLine();
        Console.WriteLine("To build a Flutter app:");
        Console.WriteLine("  cd my_flutter_app");
        Console.WriteLine("  flutter build bundle");
        Console.WriteLine();
        Console.WriteLine("To get the ICU data and engine files:");
        Console.WriteLine("  - Download from Flutter engine artifacts");
        Console.WriteLine("  - Or copy from Flutter SDK cache:");
        Console.WriteLine("    macOS: ~/flutter/bin/cache/artifacts/engine/darwin-x64/");
        Console.WriteLine("    Linux: ~/flutter/bin/cache/artifacts/engine/linux-x64/");
        Console.WriteLine("    Windows: ~\\flutter\\bin\\cache\\artifacts\\engine\\windows-x64\\");
        Console.WriteLine();
        Console.WriteLine("---");
        Console.WriteLine();
        DemoWithoutEngine();
    }

    private static void DemoWithoutEngine()
    {
        Console.WriteLine("Running demonstration without Flutter engine...");
        Console.WriteLine();

        // Demonstrate the API without requiring an actual Flutter engine
        Console.WriteLine("1. FlutterEmbedderOptions Configuration:");
        var options = new FlutterEmbedderOptions
        {
            AssetsPath = "/path/to/flutter_assets",
            IcuDataPath = "/path/to/icudtl.dat",
            AotLibraryPath = null, // JIT mode
            InitialWidth = 1280,
            InitialHeight = 720,
            PixelRatio = 2.0,
            UseSoftwareRenderer = false,
            DartEntrypoint = "main",
        };
        Console.WriteLine($"   Assets: {options.AssetsPath}");
        Console.WriteLine($"   Size: {options.InitialWidth}x{options.InitialHeight}");
        Console.WriteLine($"   PixelRatio: {options.PixelRatio}");
        Console.WriteLine($"   Renderer: {(options.UseSoftwareRenderer ? "Software" : "OpenGL")}");
        Console.WriteLine();

        Console.WriteLine("2. FlutterWindowOptions Configuration:");
        var windowOptions = new FlutterWindowOptions
        {
            Width = 1280,
            Height = 720,
            Title = "My Flutter App",
            Resizable = true,
            MinWidth = 320,
            MinHeight = 480,
        };
        Console.WriteLine($"   Title: {windowOptions.Title}");
        Console.WriteLine($"   Size: {windowOptions.Width}x{windowOptions.Height}");
        Console.WriteLine($"   MinSize: {windowOptions.MinWidth}x{windowOptions.MinHeight}");
        Console.WriteLine($"   Resizable: {windowOptions.Resizable}");
        Console.WriteLine();

        Console.WriteLine("3. Pointer Event Types:");
        var pointerDown = FlutterPointerEvent.Create(
            FlutterPointerPhase.Down, 100, 200, 
            buttons: (long)FlutterPointerButtons.Primary);
        Console.WriteLine($"   Down: ({pointerDown.X}, {pointerDown.Y}) Phase={pointerDown.Phase}");

        var pointerMove = FlutterPointerEvent.Create(
            FlutterPointerPhase.Move, 150, 250,
            buttons: (long)FlutterPointerButtons.Primary);
        Console.WriteLine($"   Move: ({pointerMove.X}, {pointerMove.Y}) Phase={pointerMove.Phase}");

        var scroll = FlutterPointerEvent.CreateScroll(100, 100, 0, -120);
        Console.WriteLine($"   Scroll: Delta=({scroll.ScrollDeltaX}, {scroll.ScrollDeltaY})");
        Console.WriteLine();

        Console.WriteLine("4. Key Event Types:");
        var keyDown = FlutterKeyEvent.Create(
            FlutterKeyEventType.Down, 
            physical: 0x00070004, // 'A' 
            logical: 0x00000061); // 'a'
        Console.WriteLine($"   KeyDown: Type={keyDown.Type} Physical=0x{keyDown.Physical:X8}");
        Console.WriteLine();

        Console.WriteLine("5. Window Metrics Event:");
        var metrics = FlutterWindowMetricsEvent.Create(1920, 1080, 1.5);
        Console.WriteLine($"   Size: {metrics.Width}x{metrics.Height}");
        Console.WriteLine($"   PixelRatio: {metrics.PixelRatio}");
        Console.WriteLine();

        Console.WriteLine("Demonstration complete!");
    }

    private static void RunFlutterApp(string assetsPath, string icuDataPath, string? aotLibraryPath)
    {
        // Create window options
        var windowOptions = new FlutterWindowOptions
        {
            Width = 800,
            Height = 600,
            Title = "Flutter App - IronDart Embedder",
            Resizable = true,
        };

        // Create embedder options
        var embedderOptions = new FlutterEmbedderOptions
        {
            AssetsPath = Path.GetFullPath(assetsPath),
            IcuDataPath = Path.GetFullPath(icuDataPath),
            AotLibraryPath = aotLibraryPath != null ? Path.GetFullPath(aotLibraryPath) : null,
            InitialWidth = windowOptions.Width,
            InitialHeight = windowOptions.Height,
            PixelRatio = 1.0,
            UseSoftwareRenderer = false, // Use OpenGL
        };

        // Create the window
        using var window = FlutterWindowFactory.Create(windowOptions);
        
        // Create the embedder
        using var embedder = new FlutterEmbedder(embedderOptions);

        // Wire up window events to embedder
        window.Resized += (width, height, pixelRatio) =>
        {
            embedder.SendWindowMetrics(width, height, pixelRatio);
        };

        window.PointerEvent += (evt) =>
        {
            embedder.SendPointerEvent(evt);
        };

        window.KeyEvent += (evt) =>
        {
            embedder.SendKeyEvent(evt);
        };

        window.FrameRequested += () =>
        {
            embedder.ScheduleFrame();
        };

        window.Closing += () =>
        {
            Console.WriteLine("Window closing...");
        };

        // Start the Flutter engine
        embedder.Run();

        // Show and run the window
        window.Show();
        window.RunEventLoop();

        Console.WriteLine("Flutter app exited.");
    }
}
