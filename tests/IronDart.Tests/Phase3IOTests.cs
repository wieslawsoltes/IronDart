// Copyright (c) IronDart Contributors. All rights reserved.
// Licensed under the MIT License.

using IronDart.Runtime.IO;
using IronDart.Runtime.Interop;
using Xunit;

namespace IronDart.Tests;

/// <summary>
/// Phase 3: I/O and Platform tests.
/// </summary>
public class Phase3IOTests
{
    #region FileBridge Tests

    [Fact]
    public void FileBridge_Exists_ReturnsFalseForNonExistent()
    {
        Assert.False(FileBridge.Exists("/nonexistent/path/file.txt"));
    }

    [Fact]
    public void FileBridge_WriteAndReadBytes()
    {
        var path = Path.GetTempFileName();
        try
        {
            var data = new byte[] { 1, 2, 3, 4, 5 };
            FileBridge.WriteAsBytes(path, data);
            
            var read = FileBridge.ReadAsBytes(path);
            Assert.Equal(data, read);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void FileBridge_WriteAndReadString()
    {
        var path = Path.GetTempFileName();
        try
        {
            var text = "Hello, IronDart!";
            FileBridge.WriteAsString(path, text);
            
            var read = FileBridge.ReadAsString(path);
            Assert.Equal(text, read);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public async Task FileBridge_WriteAndReadStringAsync()
    {
        var path = Path.GetTempFileName();
        try
        {
            var text = "Async Hello!";
            await FileBridge.WriteAsStringAsync(path, text);
            
            var read = await FileBridge.ReadAsStringAsync(path);
            Assert.Equal(text, read);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void FileBridge_Copy()
    {
        var source = Path.GetTempFileName();
        var dest = Path.GetTempFileName();
        File.Delete(dest);
        
        try
        {
            File.WriteAllText(source, "Copy me");
            FileBridge.Copy(source, dest);
            
            Assert.True(File.Exists(dest));
            Assert.Equal("Copy me", File.ReadAllText(dest));
        }
        finally
        {
            File.Delete(source);
            File.Delete(dest);
        }
    }

    [Fact]
    public void FileBridge_Stat()
    {
        var path = Path.GetTempFileName();
        try
        {
            File.WriteAllText(path, "Test data");
            var stat = FileBridge.Stat(path);
            
            Assert.Equal(FileSystemEntityType.File, stat.Type);
            Assert.Equal(9, stat.Size); // "Test data" is 9 bytes
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void FileBridge_ReadLines()
    {
        var path = Path.GetTempFileName();
        try
        {
            File.WriteAllLines(path, new[] { "Line 1", "Line 2", "Line 3" });
            var lines = FileBridge.ReadAsLines(path).ToList();
            
            Assert.Equal(3, lines.Count);
            Assert.Equal("Line 1", lines[0]);
            Assert.Equal("Line 3", lines[2]);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void FileBridge_Rename()
    {
        var source = Path.GetTempFileName();
        var dest = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString() + ".txt");
        
        try
        {
            File.WriteAllText(source, "Rename me");
            FileBridge.Rename(source, dest);
            
            Assert.False(File.Exists(source));
            Assert.True(File.Exists(dest));
        }
        finally
        {
            if (File.Exists(source)) File.Delete(source);
            if (File.Exists(dest)) File.Delete(dest);
        }
    }

    #endregion

    #region DirectoryBridge Tests

    [Fact]
    public void DirectoryBridge_Exists()
    {
        Assert.True(DirectoryBridge.Exists(Path.GetTempPath()));
        Assert.False(DirectoryBridge.Exists("/nonexistent/directory"));
    }

    [Fact]
    public void DirectoryBridge_CreateAndDelete()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        
        try
        {
            DirectoryBridge.Create(path);
            Assert.True(Directory.Exists(path));
            
            DirectoryBridge.Delete(path);
            Assert.False(Directory.Exists(path));
        }
        finally
        {
            if (Directory.Exists(path)) Directory.Delete(path, true);
        }
    }

    [Fact]
    public void DirectoryBridge_CreateRecursive()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString(), "sub1", "sub2");
        
        try
        {
            DirectoryBridge.Create(path, recursive: true);
            Assert.True(Directory.Exists(path));
        }
        finally
        {
            var root = Path.Combine(Path.GetTempPath(), path.Split(Path.DirectorySeparatorChar)[^3]);
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    [Fact]
    public void DirectoryBridge_CreateTemp()
    {
        var tempDir = DirectoryBridge.CreateTemp("irondart_test_");
        
        try
        {
            Assert.True(Directory.Exists(tempDir));
            Assert.Contains("irondart_test_", tempDir);
        }
        finally
        {
            Directory.Delete(tempDir);
        }
    }

    [Fact]
    public void DirectoryBridge_List()
    {
        var tempDir = DirectoryBridge.CreateTemp("irondart_list_");
        
        try
        {
            // Create some files and subdirectories
            File.WriteAllText(Path.Combine(tempDir, "file1.txt"), "test");
            File.WriteAllText(Path.Combine(tempDir, "file2.txt"), "test");
            Directory.CreateDirectory(Path.Combine(tempDir, "subdir"));
            
            var entries = DirectoryBridge.List(tempDir).ToList();
            
            Assert.Equal(3, entries.Count);
            Assert.Contains(entries, e => e.Name == "file1.txt" && e.IsFile);
            Assert.Contains(entries, e => e.Name == "file2.txt" && e.IsFile);
            Assert.Contains(entries, e => e.Name == "subdir" && e.IsDirectory);
        }
        finally
        {
            Directory.Delete(tempDir, true);
        }
    }

    [Fact]
    public void DirectoryBridge_GetCurrentAndSystemTemp()
    {
        Assert.NotEmpty(DirectoryBridge.GetCurrent());
        Assert.NotEmpty(DirectoryBridge.GetSystemTemp());
    }

    #endregion

    #region PlatformBridge Tests

    [Fact]
    public void PlatformBridge_OperatingSystemDetection()
    {
        // At least one should be true
        var detected = PlatformBridge.IsLinux || PlatformBridge.IsMacOS || 
                       PlatformBridge.IsWindows || PlatformBridge.IsAndroid || 
                       PlatformBridge.IsIOS;
        Assert.True(detected);
    }

    [Fact]
    public void PlatformBridge_OperatingSystemString()
    {
        var os = PlatformBridge.OperatingSystem;
        Assert.Contains(os, new[] { "linux", "macos", "windows", "android", "ios", "unknown" });
    }

    [Fact]
    public void PlatformBridge_NumberOfProcessors()
    {
        Assert.True(PlatformBridge.NumberOfProcessors >= 1);
    }

    [Fact]
    public void PlatformBridge_PathSeparator()
    {
        Assert.True(PlatformBridge.PathSeparator == "/" || PlatformBridge.PathSeparator == "\\");
    }

    [Fact]
    public void PlatformBridge_LocalHostname()
    {
        Assert.NotEmpty(PlatformBridge.LocalHostname);
    }

    [Fact]
    public void PlatformBridge_Environment()
    {
        // Set and get an environment variable
        var testKey = "IRONDART_TEST_VAR";
        var testValue = "test_value_123";
        
        PlatformBridge.SetEnvironment(testKey, testValue);
        Assert.Equal(testValue, PlatformBridge.GetEnvironment(testKey));
        
        PlatformBridge.UnsetEnvironment(testKey);
        Assert.Null(PlatformBridge.GetEnvironment(testKey));
    }

    [Fact]
    public void PlatformBridge_GetEnvironmentAll()
    {
        var env = PlatformBridge.GetEnvironmentAll();
        Assert.NotEmpty(env);
        // PATH should exist on all systems
        Assert.True(env.ContainsKey("PATH") || env.ContainsKey("Path"));
    }

    [Fact]
    public void PlatformBridge_Version()
    {
        Assert.NotEmpty(PlatformBridge.Version);
        Assert.Contains(".NET", PlatformBridge.Version);
    }

    [Fact]
    public void PlatformBridge_CurrentPid()
    {
        var pid = ProcessBridge.CurrentPid;
        Assert.True(pid > 0);
    }

    #endregion

    #region ProcessBridge Tests

    
    [Fact]
    public void ProcessBridge_Run_Echo()
    {
        ProcessResult result;
        if (PlatformBridge.IsWindows)
        {
            result = ProcessBridge.Run("cmd", new[] { "/c", "echo", "Hello" });
        }
        else
        {
            result = ProcessBridge.Run("echo", new[] { "Hello" });
        }

        Assert.Equal(0, result.ExitCode);
        Assert.Contains("Hello", result.Stdout);
    }

    [Fact]
    public async Task ProcessBridge_RunAsync()
    {
        ProcessResult result;
        if (PlatformBridge.IsWindows)
        {
            result = await ProcessBridge.RunAsync("cmd", new[] { "/c", "echo", "Async" });
        }
        else
        {
            result = await ProcessBridge.RunAsync("echo", new[] { "Async" });
        }

        Assert.Equal(0, result.ExitCode);
        Assert.Contains("Async", result.Stdout);
    }

    [Fact]
    public void ProcessBridge_Run_WithWorkingDirectory()
    {
        var tempDir = Path.GetTempPath();
        ProcessResult result;
        
        if (PlatformBridge.IsWindows)
        {
            result = ProcessBridge.Run("cmd", new[] { "/c", "cd" }, workingDirectory: tempDir);
        }
        else
        {
            result = ProcessBridge.Run("pwd", workingDirectory: tempDir);
        }

        Assert.Equal(0, result.ExitCode);
        // Normalize paths for comparison
        Assert.Contains(Path.GetFileName(tempDir.TrimEnd(Path.DirectorySeparatorChar)), result.Stdout);
    }

    [Fact]
    public void ProcessBridge_Run_NonZeroExit()
    {
        ProcessResult result;
        if (PlatformBridge.IsWindows)
        {
            result = ProcessBridge.Run("cmd", new[] { "/c", "exit", "42" });
        }
        else
        {
            result = ProcessBridge.Run("sh", new[] { "-c", "exit 42" });
        }

        Assert.Equal(42, result.ExitCode);
    }

    #endregion

    #region SocketBridge Tests

    [Fact]
    public void SocketBridge_Lookup_Localhost()
    {
        var addresses = SocketBridge.Lookup("localhost");
        Assert.NotEmpty(addresses);
    }

    [Fact]
    public async Task SocketBridge_LookupAsync()
    {
        var addresses = await SocketBridge.LookupAsync("localhost");
        Assert.NotEmpty(addresses);
    }

    [Fact(Timeout = 5000)]
    public async Task SocketBridge_ServerAndClient()
    {
        using var server = SocketBridge.Bind("127.0.0.1", 0);
        var port = server.Port;
        
        // Start accepting in background
        var acceptTask = server.AcceptAsync();
        
        // Connect client
        using var client = await SocketBridge.ConnectAsync("127.0.0.1", port);
        
        // Get the accepted connection
        using var serverClient = await acceptTask;
        
        // Test communication
        await client.WriteAsync(System.Text.Encoding.UTF8.GetBytes("Hello Server!\n"));
        await client.FlushAsync();
        
        var received = serverClient.ReadLine();
        Assert.Equal("Hello Server!", received);
    }

    [Fact(Skip = "UDP can be unreliable in test environments")]
    public async Task SocketBridge_UdpSendReceive()
    {
        using var receiver = SocketBridge.BindDatagram("127.0.0.1", 0);
        var port = receiver.Port;
        
        using var sender = SocketBridge.BindDatagram("127.0.0.1", 0);
        
        var data = System.Text.Encoding.UTF8.GetBytes("UDP Test");
        await sender.SendAsync(data, "127.0.0.1", port);
        
        var datagram = await receiver.ReceiveAsync();
        Assert.Equal("UDP Test", System.Text.Encoding.UTF8.GetString(datagram.Data));
    }

    [Fact]
    public void SocketBridge_ListInterfaces()
    {
        var interfaces = SocketBridge.ListInterfaces();
        Assert.NotEmpty(interfaces);
    }

    #endregion

    #region IsolateBridge Tests

    [Fact(Timeout = 5000)]
    public async Task IsolateBridge_SpawnAndCommunicate()
    {
        var receivePort = new ReceivePort();
        
        var isolate = IsolateBridge.Spawn(msg =>
        {
            var sendPort = (SendPort)msg!;
            sendPort.Send("Hello from isolate!");
        }, receivePort.SendPort);

        // Wait for message with proper async
        var message = await receivePort.ReceiveAsync();
        Assert.Equal("Hello from isolate!", message);
    }

    [Fact(Timeout = 5000)]
    public async Task IsolateBridge_PausedAndResume()
    {
        var executed = false;
        var isolate = IsolateBridge.Spawn(_ => { executed = true; }, paused: true);
        
        await Task.Delay(50);
        Assert.False(executed);
        
        isolate.Resume();
        await Task.Delay(200);
        Assert.True(executed);
    }

    [Fact(Timeout = 5000)]
    public async Task IsolateBridge_Kill()
    {
        var cts = new CancellationTokenSource();
        var isolate = IsolateBridge.Spawn(_ =>
        {
            while (!cts.Token.IsCancellationRequested)
            {
                Thread.Sleep(10);
            }
        });

        await Task.Delay(50);
        cts.Cancel();
        isolate.Kill();
        await Task.Delay(50);
        Assert.False(isolate.IsAlive);
    }

    [Fact(Timeout = 5000)]
    public async Task ReceivePort_Listen()
    {
        var receivePort = new ReceivePort();
        var messages = new List<object?>();
        var done = new TaskCompletionSource<bool>();
        
        receivePort.Listen(msg =>
        {
            messages.Add(msg);
            if (messages.Count >= 3)
            {
                done.TrySetResult(true);
            }
        });
        
        receivePort.SendPort.Send("Message 1");
        receivePort.SendPort.Send("Message 2");
        receivePort.SendPort.Send("Message 3");
        
        await Task.WhenAny(done.Task, Task.Delay(2000));
        
        Assert.Contains("Message 1", messages);
        Assert.Contains("Message 2", messages);
        Assert.Contains("Message 3", messages);
    }

    #endregion

    #region ClrBridge Tests

    [Fact]
    public void ClrBridge_GetType()
    {
        var type = ClrBridge.GetType("System.String");
        Assert.NotNull(type);
        Assert.Equal(typeof(string), type);
    }

    [Fact]
    public void ClrBridge_CreateInstance()
    {
        var list = ClrBridge.CreateInstance(typeof(List<int>));
        Assert.NotNull(list);
        Assert.IsType<List<int>>(list);
    }

    [Fact]
    public void ClrBridge_CreateInstanceByName()
    {
        var sb = ClrBridge.CreateInstance("System.Text.StringBuilder");
        Assert.NotNull(sb);
        Assert.IsType<System.Text.StringBuilder>(sb);
    }

    [Fact]
    public void ClrBridge_InvokeMethod()
    {
        var list = new List<int> { 1, 2, 3 };
        var count = ClrBridge.InvokeMethod(list, "get_Count");
        Assert.Equal(3, count);
    }

    [Fact]
    public void ClrBridge_InvokeStatic()
    {
        var result = ClrBridge.InvokeStatic(typeof(Math), "Abs", -42);
        Assert.Equal(42, result);
    }

    [Fact]
    public void ClrBridge_GetSetProperty()
    {
        var sb = new System.Text.StringBuilder("Hello");
        
        var length = ClrBridge.GetProperty(sb, "Length");
        Assert.Equal(5, length);
        
        ClrBridge.SetProperty(sb, "Length", 3);
        Assert.Equal(3, sb.Length);
        Assert.Equal("Hel", sb.ToString());
    }

    [Fact]
    public void ClrBridge_CreateGenericInstance()
    {
        var dict = ClrBridge.CreateGenericInstance(
            typeof(Dictionary<,>), 
            new[] { typeof(string), typeof(int) });
        
        Assert.NotNull(dict);
        Assert.IsType<Dictionary<string, int>>(dict);
    }

    [Fact]
    public void ClrBridge_GetBaseTypes()
    {
        var baseTypes = ClrBridge.GetBaseTypes(typeof(ArgumentException)).ToList();
        
        Assert.Contains(typeof(SystemException), baseTypes);
        Assert.Contains(typeof(Exception), baseTypes);
        Assert.Contains(typeof(object), baseTypes);
    }

    [Fact]
    public void ClrBridge_GetInterfaces()
    {
        var interfaces = ClrBridge.GetInterfaces(typeof(List<int>)).ToList();
        
        Assert.Contains(typeof(IList<int>), interfaces);
        Assert.Contains(typeof(ICollection<int>), interfaces);
        Assert.Contains(typeof(IEnumerable<int>), interfaces);
    }

    [Fact]
    public void ClrBridge_LoadedAssemblies()
    {
        var assemblies = ClrBridge.GetLoadedAssemblies().ToList();
        
        Assert.NotEmpty(assemblies);
        Assert.Contains(assemblies, a => a.GetName().Name == "System.Runtime");
    }

    [Fact]
    public void ClrBridge_IsAssignableTo()
    {
        Assert.True(ClrBridge.IsAssignableTo(typeof(string), typeof(object)));
        Assert.True(ClrBridge.IsAssignableTo(typeof(List<int>), typeof(IEnumerable<int>)));
        Assert.False(ClrBridge.IsAssignableTo(typeof(int), typeof(string)));
    }

    [Fact]
    public void ClrBridge_CreateArray()
    {
        var array = ClrBridge.CreateArray(typeof(int), 5);
        
        Assert.NotNull(array);
        Assert.Equal(5, array.Length);
        Assert.IsType<int[]>(array);
    }

    [Fact]
    public void ClrObject_GetSetInvoke()
    {
        var sb = new System.Text.StringBuilder();
        var wrapper = new ClrObject(sb);
        
        // Invoke method
        wrapper.Invoke("Append", "Hello");
        wrapper.Invoke("Append", " World");
        
        // Get property
        Assert.Equal(11, wrapper["Length"]);
        
        // Call ToString
        Assert.Equal("Hello World", wrapper.ToString());
    }

    #endregion
}
