using AppKit;
using CoreFoundation;
using Foundation;
using someui.Backend.Macos;
using someui.Drawing;

namespace someui.Backend.Macos;

public sealed class MacWindowingApp : IWindowingApp
{
    public bool IsMobile => false;
    
    private readonly List<MacWindowBackend> _windows = new();
    private MacAppDelegate? _appDelegate;
    private NSTimer? _wakeupTimer;
    private bool _isRunning;
    private bool _disposed;
    private readonly MetalSharedContext _metalSharedContext = new();

    public ISharedContext GetSharedContext() => _metalSharedContext;

    public void Run(Action? onReady = null)
    {
        if (_isRunning)
            throw new InvalidOperationException("MacWindowingApp is already running.");

        _isRunning = true;

        NSApplication.Init();

        var nsApp = NSApplication.SharedApplication;

        // Required for standalone executables/apps to show a Dock icon and accept keyboard focus
        nsApp.ActivationPolicy = NSApplicationActivationPolicy.Regular;

        _appDelegate = new MacAppDelegate(() =>
        {
            // Bring app to the front once launched
            //nsApp.ActivateIgnoringOtherApps(true);
            onReady?.Invoke();
            foreach (var wnd in _windows)
                wnd.Invalidate();
        });

        nsApp.Delegate = _appDelegate;

        // Blocks the main thread until Quit() is called
        NSApplication.Main(Environment.GetCommandLineArgs());
    }

    public WindowBackend Create(WindowOptions options)
    {
        var backend = new MacWindowBackend(this, options, OnWindowClosed);
        _windows.Add(backend);
        return backend;
    }

    public void Post(Action action)
    {
        // Thread-safe: invokes `action` on the main AppKit thread on the next run loop pass
        NSRunLoop.Main.BeginInvokeOnMainThread(action);
    }

    public void CallSoon(Action action)
    {
        Post(action);
    }

    public void CallAfter(Action onWake, TimeSpan delay)
    {
        // Always manage NSTimer on the main thread
        Post(() =>
        {
            _wakeupTimer?.Invalidate();
            _wakeupTimer?.Dispose();
            _wakeupTimer = null;

            double seconds = Math.Max(0.0, delay.TotalSeconds);

            _wakeupTimer = NSTimer.CreateTimer(seconds, _ =>
            {
                _wakeupTimer = null;
                onWake();
            });

            // NSRunLoopCommonModes ensures the timer still fires during
            // live window resizing and native menu tracking
            NSRunLoop.Main.AddTimer(_wakeupTimer, NSRunLoopMode.Common);
        });
    }

    public void Quit()
    {
        Post(() =>
        {
            NSApplication.SharedApplication.Terminate(null);
        });
    }

    private void OnWindowClosed(MacWindowBackend window)
    {
        _windows.Remove(window);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        _wakeupTimer?.Invalidate();
        _wakeupTimer?.Dispose();
        _wakeupTimer = null;

        foreach (var window in _windows.ToArray())
        {
            window.Dispose();
        }
        _windows.Clear();

        _appDelegate?.Dispose();
        _appDelegate = null;
    }

    private sealed class MacAppDelegate(Action onLaunched) : NSApplicationDelegate
    {
        public override void DidFinishLaunching(NSNotification notification)
        {
            onLaunched();
        }

        public override bool ApplicationShouldTerminateAfterLastWindowClosed(NSApplication sender)
        {
            return true;
        }
    }

    public void Log(string log)
    {
        Console.WriteLine($"app: {log}");
    }
}