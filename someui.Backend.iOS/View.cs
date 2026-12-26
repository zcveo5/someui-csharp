using System;
using System.Numerics;
using CoreAnimation;
using Foundation;
using ObjCRuntime;
using UIKit;

namespace someui.Backend.iOS;

public sealed class View : UIView
{
    private UITouch? _activeTouch;
    private Vector2 _lastPoint;

    public CAMetalLayer MetalLayer => (CAMetalLayer)Layer;

    public Action<Vector2, float>? OnLayout;
    public Action<Vector2>? OnPointerMove;
    public Action<Vector2, bool>? OnPointerClick; // (pos, isDown)

    [Export("layerClass")]
    public static Class GetLayerClass() => new(typeof(CAMetalLayer));

    public View(CGRect frame) : base(frame)
    {
        MultipleTouchEnabled = false;
        UserInteractionEnabled = true;
    }

    public event Action? SafeInsetsChange; 

    public override void SafeAreaInsetsDidChange()
    {
        base.SafeAreaInsetsDidChange();
        SafeInsetsChange?.Invoke();
    }

    public override void LayoutSubviews()
    {
        base.LayoutSubviews();
        var size = new Vector2((float)Bounds.Width, (float)Bounds.Height);
        OnLayout?.Invoke(size, (float)ContentScaleFactor);
    }

    public override void TouchesBegan(NSSet touches, UIEvent? evt)
    {
        if (_activeTouch != null) return;
        if (touches.AnyObject is not UITouch touch) return;

        _activeTouch = touch;
        _lastPoint = GetPoint(touch);
        OnPointerMove?.Invoke(_lastPoint);
        OnPointerClick?.Invoke(_lastPoint, true);
    }

    public override void TouchesMoved(NSSet touches, UIEvent? evt)
    {
        if (_activeTouch == null || !touches.Contains(_activeTouch)) return;

        _lastPoint = GetPoint(_activeTouch);
        OnPointerMove?.Invoke(_lastPoint);
    }

    public override void TouchesEnded(NSSet touches, UIEvent? evt)
    {
        if (_activeTouch == null || !touches.Contains(_activeTouch)) return;

        var pt = GetPoint(_activeTouch);
        _activeTouch = null;
        OnPointerClick?.Invoke(pt, false);
        OnPointerMove?.Invoke(new Vector2(-9999, -9999)); // сброс hover
    }

    public override void TouchesCancelled(NSSet touches, UIEvent? evt)
    {
        if (_activeTouch == null || !touches.Contains(_activeTouch)) return;

        _activeTouch = null;
        OnPointerClick?.Invoke(_lastPoint, false);
        OnPointerMove?.Invoke(new Vector2(-9999, -9999));
    }

    private Vector2 GetPoint(UITouch touch)
    {
        var loc = touch.LocationInView(this);
        return new Vector2((float)loc.X, (float)loc.Y);
    }
}