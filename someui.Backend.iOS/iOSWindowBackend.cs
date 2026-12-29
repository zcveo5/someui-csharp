using System;
using System.Drawing;
using System.Numerics;
using CoreAnimation;
using Foundation;
using someui.Drawing;

namespace someui.Backend.iOS;

public sealed class iOSWindowBackend : WindowBackend
{
    public readonly View View;
    private readonly MetalWindowContext _windowContext;
    private readonly CADisplayLink _displayLink;

    private bool _dirty = true;
    private bool _isAnimationRunning;
    private double _lastTimestamp;

    public override string Title { get => ""; set { } }
    public override Vector2 Position { get => Vector2.Zero; set { } }
    public override Vector2 Size
    {
        get => new((float)View.Bounds.Width, (float)View.Bounds.Height);
        set { }
    }
    public override float ScaleFactor => (float)View.ContentScaleFactor;
    public override bool IsVisible { get => !View.Hidden; set => View.Hidden = !value; }
    public override bool IsFocused { get => true; set { } }
    public override bool IsResizeable { get => false; set { } }
    public override Header Header { get => Header.System; set { } }
    public override IWindowContext WindowContext => _windowContext;
    
    public override bool NeedMaximizeButtonRect => false;
    public override bool NeedSystemButtonsCreate => false;
    public override Thickness SystemButtonsSize => Thickness.Zero;

    public override bool IsAnimationRunning
    {
        get => _isAnimationRunning;
        set
        {
            _isAnimationRunning = value;
            if (value) Invalidate();
        }
    }

    public override Thickness SafeInsets
    {
        get
        {
            var i = View.SafeAreaInsets;
            return new Thickness((float)i.Left, (float)i.Top, (float)i.Right, (float)i.Bottom);
        }
    }
    
    private float GetEffectiveScale()
    {
        var s = (float)(View.Window?.WindowScene?.Screen.Scale ?? View.Window?.Screen.Scale ?? 1);
        return s > 0 ? s : (float)View.ContentScaleFactor;
    }

    public iOSWindowBackend(CGRect frame, MetalSharedContext sharedContext)
    {
        View = new View(frame);
        View.SafeInsetsChange += () => OnSafeInsetsChange?.Invoke(SafeInsets);
        _windowContext = sharedContext.CreateContext(this) as MetalWindowContext ?? 
                         throw new InvalidOperationException("sharedContext.CreateContext returned not MetalWindowContext");

        OnSafeInsetsChange?.Invoke(SafeInsets);
        
        View.OnLayout = (size, scale) =>
        {
            var realScale = scale > 1f ? scale : GetEffectiveScale();
            _windowContext.Resize((int)size.X, (int)size.Y, realScale);
            OnResize?.Invoke(size);
            Invalidate();
        };

        View.OnPointerMove = pos => OnMouseMove?.Invoke(pos);
        View.OnPointerClick = (pos, isDown) => OnClick?.Invoke(new ClickEvent(pos, MouseButton.Left, isDown));
        View.OnZoom += (pos, scale) => OnZoom?.Invoke(pos, scale);

        _displayLink = CADisplayLink.Create(OnDisplayLinkTick);
        _displayLink.AddToRunLoop(NSRunLoop.Main, NSRunLoopMode.Common);
        if (OperatingSystem.IsIOSVersionAtLeast(15))
        {
            _displayLink.PreferredFrameRateRange = new CAFrameRateRange
            {
                Minimum = 60,
                Maximum = 120,
                Preferred = 120
            };
        }
        else
        {
            _displayLink.PreferredFramesPerSecond = 120;
        }
    }

    private void OnDisplayLinkTick()
    {
        double now = _displayLink.Timestamp;
        if (_lastTimestamp == 0)
            _lastTimestamp = now;

        float dt = (float)Math.Clamp(now - _lastTimestamp, 0.0, 0.05);
        _lastTimestamp = now;

        if (!_dirty && !_isAnimationRunning)
            return;

        _dirty = false;

        if (_isAnimationRunning)
            OnAnimationFrame?.Invoke(dt);

        if (OnRedraw is not null)
            _windowContext.Frame(surface => OnRedraw(surface));
    }

    public override void Invalidate()
    {
        _dirty = true;
    }

    public override void Close() { }

    public override void Dispose()
    {
        _displayLink.Invalidate();
        _displayLink.Dispose();
        _windowContext.Dispose();
        View.Dispose();
    }
}