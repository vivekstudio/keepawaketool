using System;
using System.Threading;
using KeepAwakeTool.Platform.Mac.Interop;

namespace KeepAwakeTool.Platform.Mac;

/// <summary>
/// Owns a dedicated background thread running a CFRunLoop. Mirrors the Windows
/// hidden-message-pump design (one persistent thread; work marshaled onto it).
/// </summary>
/// <remarks>
/// CFRunLoopRun returns at once when the loop has no sources, and the thread's run loop is
/// freed when the thread ends. v1.0.1 called CFRunLoopStop on such a freed loop at Quit, which
/// faulted over and over and froze the app. The loop is now retained for the object's lifetime,
/// so stopping it is always safe.
/// </remarks>
internal sealed class RunLoopThread : IDisposable
{
    private readonly Thread _thread;
    private readonly ManualResetEventSlim _ready = new(false);
    private IntPtr _runLoop;
    private bool _disposed;

    public RunLoopThread(string name, Action onRunLoopStarted)
    {
        _thread = new Thread(() =>
        {
            try
            {
                var rl = CoreFoundation.CFRunLoopGetCurrent();
                _runLoop = rl == IntPtr.Zero ? IntPtr.Zero : CoreFoundation.CFRetain(rl);
                onRunLoopStarted();
            }
            finally
            {
                _ready.Set();
            }
            CoreFoundation.CFRunLoopRun();
        }) { IsBackground = true, Name = name };
    }

    public IntPtr RunLoop => _runLoop;

    /// <summary>
    /// Starts the background thread and blocks until the run-loop init action has
    /// completed and the thread is about to call CFRunLoopRun. Throws if the init
    /// action fails to signal readiness within 5 seconds.
    /// </summary>
    public void Start()
    {
        _thread.Start();
        if (!_ready.Wait(TimeSpan.FromSeconds(5)))
            throw new TimeoutException(
                $"RunLoopThread '{_thread.Name}' did not signal readiness within 5s.");
    }

    /// <summary>True while the thread is still inside its run loop.</summary>
    public bool IsRunning => _thread.IsAlive;

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        var rl = _runLoop;
        if (rl != IntPtr.Zero)
        {
            CoreFoundation.CFRunLoopStop(rl);
            CoreFoundation.CFRunLoopWakeUp(rl);
        }
        if (_thread.IsAlive) _thread.Join(2000);
        if (rl != IntPtr.Zero)
        {
            _runLoop = IntPtr.Zero;
            CoreFoundation.CFRelease(rl);
        }
        _ready.Dispose();
    }
}
