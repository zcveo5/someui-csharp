using System;
using System.Collections.Generic;
using System.Linq;
using SkiaSharp;

namespace someui;

internal static class WidgetStatic
{
    private static int _widgetId;

    public static readonly SKPaint WhiteDebugPaint = new SKPaint() { Color = SKColors.White };
    public static readonly SKPaint RedDebugPaint = new SKPaint() { Color = SKColors.Red };
    public static readonly SKPaint RedStrokeDebugPaint = new SKPaint() { Color = SKColors.Red, StrokeWidth = 2f, IsStroke = true};
    public static readonly SKPaint HalfGreenDebugPaint = new SKPaint() { Color = SKColors.Green.WithAlpha(127) };
    public static readonly SKPaint HalfRedDebugPaint = new SKPaint() { Color = SKColors.Red.WithAlpha(127) };
    public static readonly SKFont DebugFont = new SKFont(SKTypeface.Default, 14);

    public static int GetId()
    {
        _widgetId++;
        return _widgetId;
    }
}

public struct MouseEvents
{
    
    public Action<float, float> OnLeftButtonPress;
    public Action<float, float> OnLeftButtonRelease;
    
    public Action<float, float> OnRightButtonPress;
    public Action<float, float> OnRightButtonRelease;
    
    public Action<float, float> OnHoverEnter;
    public Action<float, float> OnHover;
    public Action<float, float> OnHoverExit;
    
    public Action<float, float> OnScroll;
}

public struct ScrollOffset(float x = 0, float y = 0)
 {
     public float X = x;
     public float Y = y;
 
     public override string ToString()
     {
         return $"ScrollOffset(X={X}, Y={Y})";
     }
 }

public class BaseWidget 
{
    public bool ClipSelf = true;
    public bool Debug = false;

    public bool Clickable = true;
    public bool Hoverable = true;
    public bool Scrollable = false;

    public bool HoveredNow = false;
    public bool HeldNow = false;
    
    public ScrollOffset ChildrenScrollOffset;

    public List<string> Tags = new();
    
    public readonly int Id = WidgetStatic.GetId();
    public string Name = "";
    public BaseWidget? Parent { get; private set; }
    public BaseWidget Window { get; private set; }
    public Window? RealWindow;

    private readonly List<BaseWidget> _children = [];

    public List<BaseWidget> Children => _children;

    public float RequiredX      {get; protected set;} = 0;
    public float RequiredY      {get; protected set;} = 0;
    public float RequiredWidth  {get; protected set;} = 0;
    public float RequiredHeight {get; protected set;} = 0;
    
    public float ActualX      = 0;
    public float ActualY      = 0;
    public float ActualWidth  = 0;
    public float ActualHeight = 0;

    public float ActualGlobalX { get; private set; } = 0;
    public float ActualGlobalY { get; private set; } = 0;

    public event Action? OnResize;
    public event Action? OnRepos;
    public event Action? OnActualSet;

    public MouseEvents MouseEvents = new();

    public int ZIndex
    {
        get;
        set
        {
            field = value;
            foreach (var child in _children)
            {
                child.ZIndex = PeakZ() + 1;
            }
        }
    } = 0;

    public SKRect? AbsoluteClipRect
    {
        get;
        protected set; }

    public bool Enabled
    {
        get;
        set
        {
            field = value;
            RealWindow?.InvalidateFlat();
        }
    } = true;

    private List<WidgetBehavior> _behaviors = new();

    public void AddBehavior(WidgetBehavior behavior)
    {
        _behaviors.Add(behavior);
        behavior.OnAttach(this);
    }

    public void RemoveBehavior(WidgetBehavior behavior)
    {
        behavior.OnDeattach(this);
        _behaviors.Remove(behavior);
    }

    public float ActualX1 => ActualX + ActualWidth;
    public float ActualY1 => ActualY + ActualHeight;
    
    public BaseWidget(BaseWidget? parent, Window? realWindow = null)
    {
        Real = this;
        Name = $"{GetType()}";

        ChildrenScrollOffset = new ScrollOffset();

        parent = parent?.Real;
        
        Parent = parent;
        Window = parent == null ? this : parent.Window;
        RealWindow = parent?.RealWindow ?? realWindow ?? null;
        
        Parent?.OnResize += RebuildGlobal;

        if (Parent != null)
        {
            ZIndex = Parent.PeakZ() + 1;
        }
        
        if (DebugLogger.Enabled)
            DebugLogger.LogWidgetCreation(this);
        
        Parent?.AddChild(this);

        MouseEvents.OnScroll += (dx, dy) =>
        {
            var predictX = ChildrenScrollOffset.X + dx;
            var predictY = ChildrenScrollOffset.Y + dy;
            predictX = Math.Clamp(predictX, Math.Min(0, (-_peakX1Child?.ActualX1 ?? 0) + ActualWidth), 0);
            predictY = Math.Clamp(predictY, Math.Min(0, (-_peakY1Child?.ActualY1 ?? 0) + ActualHeight), 0);
            ChildrenScrollOffset.X = predictX;
            ChildrenScrollOffset.Y = predictY;
            RealWindow?.Invalidate();
            foreach (var child in Children)
            {
                child.RebuildGlobalTree();
            }
        };
    }
    
    public void RebuildGlobalTree()
    {
        RebuildGlobal();
        foreach (var child in _children)
        {
            child.RebuildGlobalTree();
        }
    }

    public BaseWidget Real;

    public void SetParent(BaseWidget parent)
    {
        var oldWindow = RealWindow;
        Parent?.RemoveChild(this);
        Parent = parent;
        Parent?.AddChild(this);
        ZIndex = Parent?.PeakZ() ?? 0 + 1;
        Window = parent.Window;
        RealWindow = parent.RealWindow;
        foreach (var child in Children)
            child.ResolveParents();
        oldWindow?.InvalidateFlat();
        oldWindow?.InvalidateScene();
        RealWindow?.InvalidateFlat();
        RealWindow?.InvalidateScene();
    }

    private void ResolveParents()
    {
        Window = Parent!.Window;
        RealWindow = Parent!.RealWindow;
        ZIndex = Parent!.PeakZ() + 1;
    }

    public int PeakZ()
    {
        return Children.Count == 0 ? ZIndex : Math.Max(ZIndex, Children.Max(w => w.PeakZ()));
    }

    public void SetZ(int newZIndex)
    {
        ZIndex = newZIndex;
        RealWindow?.InvalidateFlat();
    }

    public override string ToString()
    {
        return $"<Widget {Name}-{Id}>";
    }

    public void SetActualSizes(float x, float y, float width, float height)
    {
        _behaviors.ForEach((b) => b.OnActualCordsSet(this, x, y, width, height));
        ActualX = x;
        ActualY = y;
        ActualWidth = width;
        ActualHeight = height;
        RebuildGlobal();
        if (RealWindow == null) return;
        var htResult = Hittest(RealWindow.CursorX, RealWindow.CursorY);
        if (!htResult && HoveredNow)
        {
            HoveredNow = false;
            MouseEvents.OnHoverExit?.Invoke(RealWindow.CursorX, RealWindow.CursorY);
        } else if (HoveredNow && htResult)
        {
            HoveredNow = true;
            MouseEvents.OnHoverEnter?.Invoke(RealWindow.CursorX, RealWindow.CursorY);
        }
        OnActualSet?.Invoke();
    }

    private void RebuildGlobal()
    {
        if (Parent == null) return;
        
        ActualGlobalX = Parent.ActualGlobalX + ActualX + ScrolledX;
        ActualGlobalY = Parent.ActualGlobalY + ActualY + ScrolledY;
        
        var localClip = new SKRect(0, 0, ActualWidth, ActualHeight);
        
        var globalClip = new SKRect(
            ActualGlobalX + localClip.Left,
            ActualGlobalY + localClip.Top,
            ActualGlobalX + localClip.Right,
            ActualGlobalY + localClip.Bottom
        );
        
        if (Parent?.AbsoluteClipRect is SKRect parentClip)
        {
            var clipped = SKRect.Intersect(parentClip, globalClip);
            AbsoluteClipRect = clipped;
        }
        else
        {
            AbsoluteClipRect = globalClip;
        }
    }

    public bool Alive { get; private set; } = true;

    public virtual void Destroy()
    {
        Alive = false;
        Parent?.RemoveChild(this);
        RealWindow?.InvalidateFlat();
    }
    
    protected virtual bool CanAddChild(BaseWidget child)
        => true;

    private BaseWidget? _peakX1Child;
    private BaseWidget? _peakY1Child;

    public void AddChild(BaseWidget widget)
    {
        if (Real != this)
        {
            Real.AddChild(widget);
            return;
        }
        
        if (!CanAddChild(widget))
            throw new InvalidOperationException(
                $"{GetType().Name} cannot contain {widget.GetType().Name}");
        
        if (widget == this)
            throw new InvalidOperationException(
                "A widget cannot be its own child.");

        if (_children.Contains(widget))
            throw new InvalidOperationException(
                "Widget is already a child.");

        _children.Add(widget);
        RealWindow?.InvalidateFlat();
        RealWindow?.Invalidate();

        float curX1 = 0;
        BaseWidget? curX1W = null;
        float curY1 = 0;
        BaseWidget? curY1W = null;
        
        foreach (var child in Children)
        {
            var x1 = child.ActualX + child.ActualWidth;
            var y1 = child.ActualY + child.ActualHeight;
            if (x1 > curX1)
            {
                curX1 = x1;
                curX1W = child;
            }
            if (y1 < curY1) return;
            curY1 = y1;
            curY1W = child;
        }

        _peakX1Child = curX1W;
        _peakY1Child = curY1W;
    }
    
    public void RemoveChild(BaseWidget widget)
    {
        if (Real != this)
        {
            Real.RemoveChild(widget);
            return;
        }
        _children.Remove(widget);
        RealWindow?.InvalidateFlat();
    }

    public void SetSize(float width, float height)
    {
        RequiredWidth = width;
        RequiredHeight = height;
        OnResize?.Invoke();
    }
    
    public void SetPosition(float x, float y)
    {
        RequiredX = x;
        RequiredY = y;
        OnRepos?.Invoke();
    }

    public virtual bool Hittest(float x, float y) // или bool Hittest(float x, float y)
    {
        foreach (var b in _behaviors)
        {
            var bhv = b.HittestOverride(x, y);
            if (bhv != null)
                return bhv.Value;
        }
        return _parentIntersect.Contains(x, y);
    }

    public Func<SKRect>? DrawRectOverride;

    public float ScrolledX => Parent?.ChildrenScrollOffset.X ?? 0;
    public float ScrolledY => Parent?.ChildrenScrollOffset.Y ?? 0;

    public virtual SKRect DrawRect() =>
        DrawRectOverride?.Invoke() ?? new SKRect(
            ActualGlobalX,
            ActualGlobalY,
            ActualGlobalX + ActualWidth,
            ActualGlobalY + ActualHeight
        );

    private SKRect _parentIntersect = new();

    public SKRect ClickableZone => _parentIntersect;

    public bool Draw(SKCanvas canvas, SKSurface surface)
    {
        var drawRect = DrawRect();
        canvas.Save();
        SKRect? effectiveClip = (AbsoluteClipRect, Parent?.AbsoluteClipRect) switch
        {
            ({ } selfClip, { } parentClip) => SKRect.Intersect(selfClip, parentClip),
            ({ } selfClip, null)          => selfClip,
            (null, { } parentClip)         => parentClip,
            (null, null)                   => null
        };

// Для hit-test: если клип задан, ограничиваем им; если нет — используем границы узла
        _parentIntersect = effectiveClip ?? SKRect.Empty;

        if (_parentIntersect.IsEmpty) return false;

// Для рендера: ClipSelf управляет только вызовом ClipRect
        if (ClipSelf && effectiveClip is { IsEmpty: false } clipToApply)
        {
            canvas.ClipRect(clipToApply);
        }   
        canvas.Translate(drawRect.Left, drawRect.Top);
        DrawContent(canvas, surface);
        canvas.Restore();
        if (DebugLogger.EnabledHover && HoveredNow)
        {
            canvas.Save();
            canvas.Translate(drawRect.Left, drawRect.Top);
            canvas.DrawRect(new SKRect(0, 0, ActualWidth, ActualHeight), WidgetStatic.HalfRedDebugPaint);
            canvas.Restore();
            return true;
        }

        return false;
    }

    public void DrawDebug(SKCanvas canvas)
    {
        var curY = 1;
        canvas.DrawRect(_parentIntersect, WidgetStatic.HalfGreenDebugPaint);
        canvas.DrawRect(new SKRect(0, 0, 500, 36), WidgetStatic.RedDebugPaint);
        canvas.DrawText($"WID: {Id} NAME: {Name}", 0, curY * 12, WidgetStatic.DebugFont, WidgetStatic.WhiteDebugPaint);
        curY++;
        if (Scrollable)
        {
            canvas.DrawText(
                $"[SclCnt] ScrollX {ChildrenScrollOffset.X} Y {ChildrenScrollOffset.Y} PeakY1Id: {_peakY1Child?.Id} Cord: {_peakY1Child?.ActualY1}",
                0, curY * 12, WidgetStatic.DebugFont, WidgetStatic.WhiteDebugPaint);
            curY++;
        }

        if (Parent?.Scrollable ?? false)
        {
            canvas.DrawText(
                $"[SclChd] Y1: {ActualY1} Y {ActualY} H {ActualHeight}  InT: {_parentIntersect}",
                0, curY * 12, WidgetStatic.DebugFont, WidgetStatic.WhiteDebugPaint);
            curY++;
        }
    }
    
    protected virtual void DrawContent(SKCanvas ctx, SKSurface surface)
    { }

    public virtual string? GetDebugString()
    {
        return null;
    }
    
}