using AppKit;
using CoreAnimation;
using Foundation;

namespace someui.Backend.Macos;

public sealed class MacDisplayLink : NSObject
{
    private CADisplayLink? _displayLink;
    private readonly Action<float>? _onFrame;
    private DateTime _lastTime;

    public MacDisplayLink(NSWindow window, Action<float>? onFrame)
    {
        _onFrame = onFrame;

        // Creates a display link bound to this window's current screen (supports ProMotion 120Hz)
        _displayLink = window.GetDisplayLink(this, new ObjCRuntime.Selector("onTick:"));
        _displayLink.Paused = true;
        _displayLink.AddToRunLoop(NSRunLoop.Main, NSRunLoopMode.Common);
    }

    public void Start()
    {
        if (_displayLink is null || !_displayLink.Paused || _onFrame is null) return;
        _lastTime = DateTime.UtcNow;
        _displayLink.Paused = false;
    }

    public void Stop()
    {
        if (_displayLink is null || _displayLink.Paused) return;
        _displayLink.Paused = true;
    }

    [Export("onTick:")]
    private void OnTick(CADisplayLink link)
    {
        var now = DateTime.UtcNow;
        var dt = (float)(now - _lastTime).TotalSeconds;
        _lastTime = now;

        _onFrame?.Invoke(dt);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _displayLink?.Invalidate();
            _displayLink?.Dispose();
            _displayLink = null;
        }
        base.Dispose(disposing);
    }
}