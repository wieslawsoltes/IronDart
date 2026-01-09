// Copyright (c) IronDart Contributors. All rights reserved.
// Licensed under the MIT License.

using System.Collections.Concurrent;
using System.Threading.Channels;

namespace IronDart.Runtime.Core;

/// <summary>
/// Async bridges for dart:async.
/// Provides scheduler and timer integration with .NET.
/// </summary>
public static class AsyncBridge
{
    private static SynchronizationContext? _synchronizationContext;
    private static readonly ConcurrentQueue<Action> s_microtaskQueue = new();
    private static bool _processingMicrotasks;

    /// <summary>
    /// Gets or sets the synchronization context used for scheduling.
    /// </summary>
    public static SynchronizationContext? SynchronizationContext
    {
        get => _synchronizationContext ?? System.Threading.SynchronizationContext.Current;
        set => _synchronizationContext = value;
    }

    #region Microtask Scheduling

    /// <summary>
    /// Schedules a microtask to be executed.
    /// Microtasks are executed before the next timer/event callback.
    /// </summary>
    public static void ScheduleMicrotask(Action callback)
    {
        if (callback == null) throw new ArgumentNullException(nameof(callback));
        
        s_microtaskQueue.Enqueue(callback);
        
        if (!_processingMicrotasks)
        {
            ProcessMicrotasks();
        }
    }

    /// <summary>
    /// Processes all pending microtasks.
    /// </summary>
    private static void ProcessMicrotasks()
    {
        if (_processingMicrotasks) return;
        
        _processingMicrotasks = true;
        try
        {
            while (s_microtaskQueue.TryDequeue(out var callback))
            {
                try
                {
                    callback();
                }
                catch (Exception ex)
                {
                    // In Dart, uncaught errors in microtasks go to the current Zone's error handler
                    ZoneErrorHandler?.Invoke(ex);
                }
            }
        }
        finally
        {
            _processingMicrotasks = false;
        }
    }

    /// <summary>
    /// Handler for uncaught errors in async operations.
    /// </summary>
    public static Action<Exception>? ZoneErrorHandler { get; set; }

    #endregion

    #region Timer Support

    /// <summary>
    /// Creates a timer that fires once after the given duration.
    /// </summary>
    public static DartTimer CreateTimer(Duration duration, Action callback)
    {
        return new DartTimer(duration, callback, periodic: false);
    }

    /// <summary>
    /// Creates a periodic timer that fires repeatedly.
    /// </summary>
    public static DartTimer CreatePeriodicTimer(Duration duration, Action<DartTimer> callback)
    {
        return new DartTimer(duration, callback);
    }

    /// <summary>
    /// Runs a callback asynchronously (equivalent to Timer.run).
    /// </summary>
    public static void RunAsync(Action callback)
    {
        CreateTimer(Duration.Zero, callback);
    }

    #endregion

    #region Future Support

    /// <summary>
    /// Creates a completed Future with the given value.
    /// </summary>
    public static Task<T> FutureValue<T>(T value) => Task.FromResult(value);

    /// <summary>
    /// Creates a failed Future with the given error.
    /// </summary>
    public static Task<T> FutureError<T>(Exception error)
    {
        return Task.FromException<T>(error);
    }

    /// <summary>
    /// Creates a delayed Future.
    /// </summary>
    public static async Task<T> FutureDelayed<T>(Duration duration, Func<T> computation)
    {
        await Task.Delay(duration.ToTimeSpan());
        return computation();
    }

    /// <summary>
    /// Creates a delayed Future (void).
    /// </summary>
    public static async Task FutureDelayed(Duration duration, Action? computation = null)
    {
        await Task.Delay(duration.ToTimeSpan());
        computation?.Invoke();
    }

    /// <summary>
    /// Waits for all futures to complete.
    /// </summary>
    public static Task<T[]> FutureWait<T>(IEnumerable<Task<T>> futures)
    {
        return Task.WhenAll(futures);
    }

    /// <summary>
    /// Waits for any future to complete.
    /// </summary>
    public static Task<Task<T>> FutureAny<T>(IEnumerable<Task<T>> futures)
    {
        return Task.WhenAny(futures);
    }

    /// <summary>
    /// Executes futures in sequence (forEach equivalent).
    /// </summary>
    public static async Task FutureForEach<T>(IEnumerable<T> items, Func<T, Task> action)
    {
        foreach (var item in items)
        {
            await action(item);
        }
    }

    /// <summary>
    /// Creates a microtask-scheduled Future.
    /// </summary>
    public static Task<T> FutureMicrotask<T>(Func<T> computation)
    {
        var tcs = new TaskCompletionSource<T>();
        ScheduleMicrotask(() =>
        {
            try
            {
                tcs.SetResult(computation());
            }
            catch (Exception ex)
            {
                tcs.SetException(ex);
            }
        });
        return tcs.Task;
    }

    /// <summary>
    /// Syncs a Future (blocks until complete).
    /// </summary>
    public static T FutureSync<T>(Task<T> future)
    {
        return future.GetAwaiter().GetResult();
    }

    #endregion

    #region Completer Support

    /// <summary>
    /// Creates a new Completer.
    /// </summary>
    public static DartCompleter<T> CreateCompleter<T>()
    {
        return new DartCompleter<T>();
    }

    /// <summary>
    /// Creates a sync Completer.
    /// </summary>
    public static DartCompleter<T> CreateSyncCompleter<T>()
    {
        return new DartCompleter<T>(synchronous: true);
    }

    #endregion

    #region Stream Support

    /// <summary>
    /// Creates a stream controller.
    /// </summary>
    public static DartStreamController<T> CreateStreamController<T>(
        bool sync = false,
        Action? onListen = null,
        Action? onPause = null,
        Action? onResume = null,
        Action? onCancel = null)
    {
        return new DartStreamController<T>(sync, onListen, onPause, onResume, onCancel);
    }

    /// <summary>
    /// Creates a broadcast stream controller.
    /// </summary>
    public static DartStreamController<T> CreateBroadcastStreamController<T>(
        bool sync = false,
        Action? onListen = null,
        Action? onCancel = null)
    {
        return new DartStreamController<T>(sync, onListen, null, null, onCancel, broadcast: true);
    }

    /// <summary>
    /// Creates a stream from an iterable.
    /// </summary>
    public static async IAsyncEnumerable<T> StreamFromIterable<T>(IEnumerable<T> elements)
    {
        foreach (var element in elements)
        {
            yield return element;
        }
        await Task.CompletedTask; // Make it truly async
    }

    /// <summary>
    /// Creates a stream from a future.
    /// </summary>
    public static async IAsyncEnumerable<T> StreamFromFuture<T>(Task<T> future)
    {
        yield return await future;
    }

    /// <summary>
    /// Creates a periodic stream.
    /// </summary>
    public static async IAsyncEnumerable<int> StreamPeriodic(Duration period, Func<int, int>? computation = null)
    {
        var count = 0;
        while (true)
        {
            await Task.Delay(period.ToTimeSpan());
            yield return computation?.Invoke(count) ?? count;
            count++;
        }
    }

    /// <summary>
    /// Creates an empty stream.
    /// </summary>
    public static async IAsyncEnumerable<T> StreamEmpty<T>()
    {
        yield break;
#pragma warning disable CS0162
        await Task.CompletedTask;
#pragma warning restore CS0162
    }

    /// <summary>
    /// Creates a stream with a single error.
    /// </summary>
    public static async IAsyncEnumerable<T> StreamError<T>(Exception error)
    {
        await Task.CompletedTask;
        throw error;
#pragma warning disable CS0162
        yield break;
#pragma warning restore CS0162
    }

    #endregion
}

/// <summary>
/// Dart Timer implementation.
/// </summary>
public sealed class DartTimer : IDisposable
{
    private readonly System.Threading.Timer _timer;
    private bool _isActive = true;
    private int _tick;

    internal DartTimer(Duration duration, Action callback, bool periodic = false)
    {
        var delay = duration.ToTimeSpan();
        if (delay < TimeSpan.Zero) delay = TimeSpan.Zero;
        
        _timer = new System.Threading.Timer(
            _ =>
            {
                if (!_isActive) return;
                try
                {
                    callback();
                    if (!periodic)
                    {
                        _isActive = false;
                    }
                    else
                    {
                        _tick++;
                    }
                }
                catch (Exception ex)
                {
                    AsyncBridge.ZoneErrorHandler?.Invoke(ex);
                }
            },
            null,
            delay,
            periodic ? delay : Timeout.InfiniteTimeSpan
        );
    }

    internal DartTimer(Duration duration, Action<DartTimer> callback)
    {
        var delay = duration.ToTimeSpan();
        if (delay < TimeSpan.Zero) delay = TimeSpan.Zero;
        
        _timer = new System.Threading.Timer(
            _ =>
            {
                if (!_isActive) return;
                try
                {
                    callback(this);
                    _tick++;
                }
                catch (Exception ex)
                {
                    AsyncBridge.ZoneErrorHandler?.Invoke(ex);
                }
            },
            null,
            delay,
            delay
        );
    }

    /// <summary>
    /// Whether the timer is still active.
    /// </summary>
    public bool IsActive => _isActive;

    /// <summary>
    /// The number of times the timer has fired (for periodic timers).
    /// </summary>
    public int Tick => _tick;

    /// <summary>
    /// Cancels the timer.
    /// </summary>
    public void Cancel()
    {
        _isActive = false;
        _timer.Change(Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
    }

    public void Dispose()
    {
        Cancel();
        _timer.Dispose();
    }
}

/// <summary>
/// Dart Completer implementation.
/// </summary>
public sealed class DartCompleter<T>
{
    private readonly TaskCompletionSource<T> _tcs;
    private bool _isCompleted;

    internal DartCompleter(bool synchronous = false)
    {
        _tcs = new TaskCompletionSource<T>(
            synchronous 
                ? TaskCreationOptions.RunContinuationsAsynchronously 
                : TaskCreationOptions.None);
    }

    /// <summary>
    /// The future that will be completed.
    /// </summary>
    public Task<T> Future => _tcs.Task;

    /// <summary>
    /// Whether the completer has been completed.
    /// </summary>
    public bool IsCompleted => _isCompleted;

    /// <summary>
    /// Completes the future with a value.
    /// </summary>
    public void Complete(T value)
    {
        if (_isCompleted)
            throw new InvalidOperationException("Completer has already been completed");
        _isCompleted = true;
        _tcs.SetResult(value);
    }

    /// <summary>
    /// Completes the future with an error.
    /// </summary>
    public void CompleteError(Exception error, string? stackTrace = null)
    {
        if (_isCompleted)
            throw new InvalidOperationException("Completer has already been completed");
        _isCompleted = true;
        _tcs.SetException(error);
    }
}

/// <summary>
/// Dart StreamController implementation.
/// </summary>
public sealed class DartStreamController<T> : IDisposable
{
    private readonly Channel<T> _channel;
    private readonly bool _sync;
    private readonly bool _broadcast;
    private readonly Action? _onListen;
    private readonly Action? _onPause;
    private readonly Action? _onResume;
    private readonly Action? _onCancel;
    private bool _isClosed;
    private bool _hasListener;
    private bool _isPaused;

    internal DartStreamController(
        bool sync,
        Action? onListen,
        Action? onPause,
        Action? onResume,
        Action? onCancel,
        bool broadcast = false)
    {
        _sync = sync;
        _broadcast = broadcast;
        _onListen = onListen;
        _onPause = onPause;
        _onResume = onResume;
        _onCancel = onCancel;
        _channel = Channel.CreateUnbounded<T>(new UnboundedChannelOptions
        {
            SingleReader = !broadcast,
            SingleWriter = false
        });
    }

    /// <summary>
    /// Whether this is a broadcast controller.
    /// </summary>
    public bool IsBroadcast => _broadcast;

    /// <summary>
    /// Whether the controller has been closed.
    /// </summary>
    public bool IsClosed => _isClosed;

    /// <summary>
    /// Whether the controller is paused.
    /// </summary>
    public bool IsPaused => _isPaused;

    /// <summary>
    /// Whether the controller has a listener.
    /// </summary>
    public bool HasListener => _hasListener;

    /// <summary>
    /// The stream for this controller.
    /// </summary>
    public ChannelReader<T> Stream => _channel.Reader;

    /// <summary>
    /// The sink for adding events.
    /// </summary>
    public DartStreamSink<T> Sink => new(this);

    /// <summary>
    /// Adds an event to the stream.
    /// </summary>
    public void Add(T value)
    {
        if (_isClosed)
            throw new InvalidOperationException("Cannot add to a closed controller");
        _channel.Writer.TryWrite(value);
    }

    /// <summary>
    /// Adds an error to the stream.
    /// </summary>
    public void AddError(Exception error)
    {
        if (_isClosed)
            throw new InvalidOperationException("Cannot add to a closed controller");
        // In .NET, we need to wrap errors differently - throw in consumer
        // For now, we propagate via Zone error handler
        AsyncBridge.ZoneErrorHandler?.Invoke(error);
    }

    /// <summary>
    /// Closes the controller.
    /// </summary>
    public void Close()
    {
        if (_isClosed) return;
        _isClosed = true;
        _channel.Writer.Complete();
    }

    /// <summary>
    /// Reads from the stream asynchronously.
    /// </summary>
    public async IAsyncEnumerable<T> ReadAllAsync()
    {
        _hasListener = true;
        _onListen?.Invoke();
        
        try
        {
            await foreach (var item in _channel.Reader.ReadAllAsync())
            {
                yield return item;
            }
        }
        finally
        {
            _hasListener = false;
            _onCancel?.Invoke();
        }
    }

    public void Dispose()
    {
        Close();
    }
}

/// <summary>
/// Dart StreamSink implementation.
/// </summary>
public readonly struct DartStreamSink<T>
{
    private readonly DartStreamController<T> _controller;

    internal DartStreamSink(DartStreamController<T> controller)
    {
        _controller = controller;
    }

    /// <summary>
    /// Adds an event to the sink.
    /// </summary>
    public void Add(T value) => _controller.Add(value);

    /// <summary>
    /// Adds an error to the sink.
    /// </summary>
    public void AddError(Exception error) => _controller.AddError(error);

    /// <summary>
    /// Closes the sink.
    /// </summary>
    public void Close() => _controller.Close();
}
