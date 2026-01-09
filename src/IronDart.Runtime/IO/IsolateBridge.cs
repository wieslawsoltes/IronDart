// Copyright (c) IronDart Contributors. All rights reserved.
// Licensed under the MIT License.

using System.Collections.Concurrent;
using System.Threading.Channels;

namespace IronDart.Runtime.IO;

/// <summary>
/// Native bridges for dart:isolate operations.
/// Provides isolate spawning and message passing support.
/// Note: In .NET, isolates are implemented as separate tasks/threads
/// with message passing via channels.
/// </summary>
public static class IsolateBridge
{
    private static int _isolateIdCounter;
    private static readonly ConcurrentDictionary<int, DartIsolate> _isolates = new();

    #region Isolate Spawning

    /// <summary>
    /// Spawns a new isolate running the specified entry point.
    /// </summary>
    public static DartIsolate Spawn(Action<object?> entryPoint, object? message = null, string? debugName = null, bool paused = false, bool errorsAreFatal = true)
    {
        var id = Interlocked.Increment(ref _isolateIdCounter);
        var isolate = new DartIsolate(id, debugName ?? $"Isolate-{id}");
        
        _isolates[id] = isolate;
        
        if (!paused)
        {
            isolate.Start(() => entryPoint(message), errorsAreFatal);
        }
        else
        {
            isolate.SetPendingWork(() => entryPoint(message), errorsAreFatal);
        }
        
        return isolate;
    }

    /// <summary>
    /// Spawns a new isolate asynchronously.
    /// </summary>
    public static Task<DartIsolate> SpawnAsync(Action<object?> entryPoint, object? message = null, string? debugName = null, bool paused = false, bool errorsAreFatal = true)
    {
        return Task.FromResult(Spawn(entryPoint, message, debugName, paused, errorsAreFatal));
    }

    /// <summary>
    /// Spawns an isolate from a URI (loads and executes code - placeholder implementation).
    /// </summary>
    public static DartIsolate SpawnUri(string uri, IList<string>? args = null, object? message = null, string? debugName = null)
    {
        throw new NotSupportedException("SpawnUri is not supported. Use Spawn with a delegate instead.");
    }

    #endregion

    #region Isolate Query

    /// <summary>
    /// Gets the current isolate.
    /// </summary>
    public static DartIsolate? Current => DartIsolate.Current;

    /// <summary>
    /// Gets an isolate by ID.
    /// </summary>
    public static DartIsolate? GetById(int id)
    {
        return _isolates.TryGetValue(id, out var isolate) ? isolate : null;
    }

    /// <summary>
    /// Gets all running isolates.
    /// </summary>
    public static IEnumerable<DartIsolate> GetAll() => _isolates.Values;

    #endregion

    #region Exit/Kill

    /// <summary>
    /// Exits the current isolate with an optional message.
    /// </summary>
    public static void Exit(SendPort? finalMessagePort = null, object? message = null)
    {
        if (finalMessagePort != null && message != null)
        {
            finalMessagePort.Send(message);
        }
        
        var current = DartIsolate.Current;
        if (current != null)
        {
            current.Kill();
        }
    }

    #endregion

    #region Cleanup

    internal static void RemoveIsolate(int id)
    {
        _isolates.TryRemove(id, out _);
    }

    #endregion
}

/// <summary>
/// Represents a Dart isolate.
/// </summary>
public sealed class DartIsolate
{
    private static readonly AsyncLocal<DartIsolate?> _current = new();
    
    private readonly int _id;
    private readonly string _debugName;
    private readonly ReceivePort _controlPort;
    private readonly CancellationTokenSource _cts;
    private Task? _task;
    private Action? _pendingWork;
    private bool _errorsAreFatal;
    private IsolateState _state = IsolateState.Created;
    private readonly object _lock = new();

    public DartIsolate(int id, string debugName)
    {
        _id = id;
        _debugName = debugName;
        _controlPort = new ReceivePort();
        _cts = new CancellationTokenSource();
    }

    /// <summary>
    /// Gets the current isolate.
    /// </summary>
    public static DartIsolate? Current => _current.Value;

    /// <summary>
    /// Gets the isolate ID.
    /// </summary>
    public int Id => _id;

    /// <summary>
    /// Gets the debug name.
    /// </summary>
    public string DebugName => _debugName;

    /// <summary>
    /// Gets the control port.
    /// </summary>
    public ReceivePort ControlPort => _controlPort;

    /// <summary>
    /// Gets the isolate state.
    /// </summary>
    public IsolateState State
    {
        get { lock (_lock) return _state; }
    }

    /// <summary>
    /// Gets whether the isolate is alive.
    /// </summary>
    public bool IsAlive => State == IsolateState.Running || State == IsolateState.Paused;

    internal void SetPendingWork(Action work, bool errorsAreFatal)
    {
        _pendingWork = work;
        _errorsAreFatal = errorsAreFatal;
        lock (_lock) _state = IsolateState.Paused;
    }

    internal void Start(Action work, bool errorsAreFatal)
    {
        lock (_lock) _state = IsolateState.Running;
        
        _task = Task.Run(() =>
        {
            _current.Value = this;
            try
            {
                work();
            }
            catch (OperationCanceledException)
            {
                // Normal cancellation
            }
            catch (Exception ex)
            {
                if (errorsAreFatal)
                {
                    Console.Error.WriteLine($"[{_debugName}] Unhandled exception: {ex}");
                    lock (_lock) _state = IsolateState.Errored;
                    return;
                }
            }
            finally
            {
                _current.Value = null;
                lock (_lock)
                {
                    if (_state != IsolateState.Errored)
                        _state = IsolateState.Terminated;
                }
                IsolateBridge.RemoveIsolate(_id);
            }
        }, _cts.Token);
    }

    /// <summary>
    /// Resumes a paused isolate.
    /// </summary>
    public void Resume()
    {
        lock (_lock)
        {
            if (_state != IsolateState.Paused || _pendingWork == null)
            {
                return;
            }
        }
        
        Start(_pendingWork!, _errorsAreFatal);
        _pendingWork = null;
    }

    /// <summary>
    /// Pauses the isolate.
    /// </summary>
    public void Pause()
    {
        // Note: True pause/resume would require cooperative yielding
        // This is a simplified implementation
        lock (_lock)
        {
            if (_state == IsolateState.Running)
            {
                _state = IsolateState.Paused;
            }
        }
    }

    /// <summary>
    /// Kills the isolate.
    /// </summary>
    public void Kill()
    {
        _cts.Cancel();
        lock (_lock) _state = IsolateState.Terminated;
        _controlPort.Close();
        IsolateBridge.RemoveIsolate(_id);
    }

    /// <summary>
    /// Pings the isolate.
    /// </summary>
    public void Ping(SendPort responsePort, object? response = null)
    {
        Task.Run(() =>
        {
            if (IsAlive)
            {
                responsePort.Send(response ?? true);
            }
        });
    }

    /// <summary>
    /// Adds an error listener.
    /// </summary>
    public void AddErrorListener(SendPort port)
    {
        // Simplified - would need more infrastructure for full support
    }

    /// <summary>
    /// Removes an error listener.
    /// </summary>
    public void RemoveErrorListener(SendPort port)
    {
        // Simplified - would need more infrastructure for full support
    }

    /// <summary>
    /// Adds an exit listener.
    /// </summary>
    public void AddOnExitListener(SendPort port, object? response = null)
    {
        _task?.ContinueWith(_ => port.Send(response ?? true));
    }

    /// <summary>
    /// Removes an exit listener.
    /// </summary>
    public void RemoveOnExitListener(SendPort port)
    {
        // Simplified - would need more infrastructure for full support
    }

    public override string ToString() => $"Isolate({_debugName})";
}

/// <summary>
/// Isolate state.
/// </summary>
public enum IsolateState
{
    Created,
    Running,
    Paused,
    Terminated,
    Errored
}

/// <summary>
/// A port for receiving messages.
/// </summary>
public sealed class ReceivePort : IDisposable
{
    private readonly Channel<object?> _channel;
    private readonly SendPort _sendPort;
    private bool _closed;

    public ReceivePort()
    {
        _channel = Channel.CreateUnbounded<object?>();
        _sendPort = new SendPort(_channel.Writer);
    }

    /// <summary>
    /// Gets the send port associated with this receive port.
    /// </summary>
    public SendPort SendPort => _sendPort;

    /// <summary>
    /// Receives a message.
    /// </summary>
    public object? Receive()
    {
        return _channel.Reader.ReadAsync().AsTask().GetAwaiter().GetResult();
    }

    /// <summary>
    /// Receives a message asynchronously.
    /// </summary>
    public async Task<object?> ReceiveAsync()
    {
        return await _channel.Reader.ReadAsync();
    }

    /// <summary>
    /// Tries to receive a message.
    /// </summary>
    public bool TryReceive(out object? message)
    {
        return _channel.Reader.TryRead(out message);
    }

    /// <summary>
    /// Listens for messages.
    /// </summary>
    public void Listen(Action<object?> handler, Action? onDone = null, Action<Exception>? onError = null, bool cancelOnError = false)
    {
        Task.Run(async () =>
        {
            try
            {
                await foreach (var message in _channel.Reader.ReadAllAsync())
                {
                    try
                    {
                        handler(message);
                    }
                    catch (Exception ex)
                    {
                        if (onError != null)
                        {
                            onError(ex);
                        }
                        if (cancelOnError)
                        {
                            break;
                        }
                    }
                }
            }
            finally
            {
                onDone?.Invoke();
            }
        });
    }

    /// <summary>
    /// Gets an async enumerable of messages.
    /// </summary>
    public IAsyncEnumerable<object?> AsStream() => _channel.Reader.ReadAllAsync();

    /// <summary>
    /// Closes the receive port.
    /// </summary>
    public void Close()
    {
        if (!_closed)
        {
            _closed = true;
            _channel.Writer.Complete();
        }
    }

    public void Dispose() => Close();
}

/// <summary>
/// A port for sending messages.
/// </summary>
public sealed class SendPort
{
    private readonly ChannelWriter<object?> _writer;

    internal SendPort(ChannelWriter<object?> writer)
    {
        _writer = writer;
    }

    /// <summary>
    /// Sends a message.
    /// </summary>
    public void Send(object? message)
    {
        _writer.TryWrite(message);
    }

    /// <summary>
    /// Sends a message asynchronously.
    /// </summary>
    public async Task SendAsync(object? message)
    {
        await _writer.WriteAsync(message);
    }
}
