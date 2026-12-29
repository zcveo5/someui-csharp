using System.Numerics;
using someui.Animators;
using someui.Widget;
using someui.Widgets;
using someui.Widgets.Behaviours;

namespace someui.Widgets.Behaviours;

public class ScrollBehaviour : WidgetBehavior
{
    private Animator2D? _scrollAnimator;

    private BaseWidget? _widget;
    
    public override void OnAttach(BaseWidget widget)
    {
        _widget = widget;
        widget.OnScroll += AddScroll;
    }

    private Vector2 ClampScroll(float x, float y)
    {
        if (_widget == null) return new Vector2(x, y);

        var contentW = _widget.HintWidth;
        var contentH = _widget.HintHeight;

        var maxX = Math.Min(0f, _widget.ActualWidth - contentW);
        var maxY = Math.Min(0f, _widget.ActualHeight - contentH);

        return new Vector2(
            Math.Clamp(x, maxX, 0f),
            Math.Clamp(y, maxY, 0f));
    }

    private void DumbScroll(float x, float y)
    {
        if (_widget == null) return;
        var clamped = ClampScroll(x, y);
        // Console.WriteLine($"{_widget} scroll: {clamped} <- {x} {y} | {_widget.PeakY1Child} {_widget.PeakX1Child} {_widget.ActualHeight}");
        _widget.ChildrenScrollOffset.X = clamped.X;
        _widget.ChildrenScrollOffset.Y = clamped.Y;
        _widget.RebuildGlobalTree();
        _widget.RealWindow?.Invalidate();
    }

    private void EnsureAnimator()
    {
        if (_widget == null) return;
        if (_scrollAnimator != null) return;

        _scrollAnimator = new Animator2D(_widget, v => DumbScroll(v.X, v.Y), smoothTime: 0.10f, epsilon:0.05f);
    }
    
    private void AnimatedScroll(float x, float y)
    {
        EnsureAnimator();
        
        if (_widget == null) return;
        if (_scrollAnimator == null) return;

        var current = _widget!.ChildrenScrollOffset.ToVector2();
        var target = ClampScroll(x, y);
        
        _scrollAnimator.SyncState(current, target, zeroVelocityIfTargetMatches:true);
        if (!_scrollAnimator.IsRunning)
            _scrollAnimator.Start(current, target);
        else
            _scrollAnimator.SetTarget(target);
    }
    
    private void AddDumbScroll(float deltaX, float deltaY)
    {
        if (_widget == null) return;
        SetScroll(_widget.ChildrenScrollOffset.X + deltaX, _widget.ChildrenScrollOffset.Y + deltaY);
    }

    private void AddAnimatedScroll(float dx, float dy)
    {
        if (_widget == null) return;
        var baseOffset = (_scrollAnimator is { IsRunning: true })
            ? _scrollAnimator.Target
            : _widget.ChildrenScrollOffset.ToVector2();

        SetScroll(baseOffset.X + dx, baseOffset.Y + dy);
    }
    
    public void AddScroll(float x, float y)
    {
        if (_widget == null) return;
        if (!_widget.Scrollable) return;
        var animate = _widget.RealWindow?.NeedAnimateScroll ?? false;
        
        if (!animate)
            AddDumbScroll(x, y);
        else 
            AddAnimatedScroll(x, y);
    }
    
    public void SetScroll(float x, float y)
    {
        if (_widget == null) return;
        if (!_widget.Scrollable) return;
        var animate = _widget.RealWindow?.NeedAnimateScroll ?? false;
        
        if (!animate)
            DumbScroll(x, y);
        else 
            AnimatedScroll(x, y);
    }

    public void ScrollToWidget(BaseWidget widget)
    {
        if (widget.Parent != _widget) return;
        if (_widget == null) return;
        
        AnimatedScroll(-widget.ActualX + _widget.ActualWidth / 2, -widget.ActualY + _widget.ActualHeight / 2);
    }
}