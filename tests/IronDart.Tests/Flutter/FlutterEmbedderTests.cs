using IronDart.Flutter.Embedder;
using Xunit;

namespace IronDart.Tests.Flutter;

/// <summary>
/// Tests for the Flutter embedder.
/// </summary>
public class FlutterEmbedderTests
{
    [Fact]
    public void FlutterEmbedderOptions_HasDefaultValues()
    {
        var options = new FlutterEmbedderOptions
        {
            AssetsPath = "/path/to/assets",
            IcuDataPath = "/path/to/icudtl.dat"
        };
        
        Assert.Equal("/path/to/assets", options.AssetsPath);
        Assert.Equal("/path/to/icudtl.dat", options.IcuDataPath);
        Assert.Equal(800, options.InitialWidth);
        Assert.Equal(600, options.InitialHeight);
        Assert.Equal(1.0, options.PixelRatio);
        Assert.False(options.UseSoftwareRenderer);
        Assert.Equal("main", options.DartEntrypoint);
        Assert.Null(options.AotLibraryPath);
        Assert.Null(options.DartArgs);
        Assert.Null(options.LogTag);
    }
    
    [Fact]
    public void FlutterEmbedderOptions_CanSetCustomValues()
    {
        var options = new FlutterEmbedderOptions
        {
            AssetsPath = "/assets",
            IcuDataPath = "/icu",
            AotLibraryPath = "/app.so",
            InitialWidth = 1920,
            InitialHeight = 1080,
            PixelRatio = 2.0,
            UseSoftwareRenderer = true,
            DartEntrypoint = "customMain",
            DartArgs = new[] { "--debug" },
            LogTag = "MyApp"
        };
        
        Assert.Equal("/assets", options.AssetsPath);
        Assert.Equal("/icu", options.IcuDataPath);
        Assert.Equal("/app.so", options.AotLibraryPath);
        Assert.Equal(1920, options.InitialWidth);
        Assert.Equal(1080, options.InitialHeight);
        Assert.Equal(2.0, options.PixelRatio);
        Assert.True(options.UseSoftwareRenderer);
        Assert.Equal("customMain", options.DartEntrypoint);
        Assert.NotNull(options.DartArgs);
        Assert.Single(options.DartArgs);
        Assert.Equal("MyApp", options.LogTag);
    }
    
    [Fact]
    public void FlutterEmbedder_ThrowsOnNullOptions()
    {
        Assert.Throws<ArgumentNullException>(() => new FlutterEmbedder(null!));
    }
    
    [Fact]
    public void FlutterEmbedder_IsNotRunningByDefault()
    {
        var options = new FlutterEmbedderOptions
        {
            AssetsPath = "/assets",
            IcuDataPath = "/icu"
        };
        
        using var embedder = new FlutterEmbedder(options);
        
        Assert.False(embedder.IsRunning);
    }
    
    [Fact]
    public void FlutterEmbedder_CanBeDisposed()
    {
        var options = new FlutterEmbedderOptions
        {
            AssetsPath = "/assets",
            IcuDataPath = "/icu"
        };
        
        var embedder = new FlutterEmbedder(options);
        embedder.Dispose();
        
        // Should not throw on double dispose
        embedder.Dispose();
    }
}
