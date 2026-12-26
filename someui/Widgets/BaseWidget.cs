using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Numerics;
using SkiaSharp;
using someui.Animators;

namespace someui.Widget;

public static class WidgetStatic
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
    
    public Action<float, float>? OnLeftButtonPress;
    public Action<float, float>? OnLeftButtonRelease;
    
    public Action<float, float>? OnRightButtonPress;
    public Action<float, float>? OnRightButtonRelease;
    
    public Action<ClickEvent>? OnClick;
    
    public Action<float, float>? OnHoverEnter;
    public Action<float, float>? OnHover;
    public Action<float, float>? OnHoverExit;
    
    public Action<float, float>? OnScroll;

    public void Reset()
    {
        OnLeftButtonPress = null;
        OnLeftButtonRelease = null;
        OnRightButtonPress = null;
        OnRightButtonRelease = null;
        OnHoverEnter = null;
        OnHover = null;
        OnHoverExit = null;
        OnScroll = null;
    }
}

public struct ScrollOffset(float x = 0, float y = 0)
 {
     public float X = x;
     public float Y = y;
 
     public override string ToString()
     {
         return $"ScrollOffset(X={X}, Y={Y})";
     }

     public Vector2 ToVector2() => new Vector2(X, Y);
 }

public class BaseWidget : IDisposable
{
    public bool ClipSelf = true;
    public bool Clickable = true;
    public bool Hoverable = true;
    public bool Scrollable
    {
        get;
        set
        {
            field = value;
            if (value && !TryGetBehavior<ScrollBehaviour>(out _))
                AddBehavior(new ScrollBehaviour());
        }
    } = false;

    public ScrollBehaviour? ScrollBehaviour => GetBehavior<ScrollBehaviour>();

    public bool HoveredNow;
    public bool HeldNow = false;
    
    public ScrollOffset ChildrenScrollOffset;

    public List<string> Tags = [];
    
    public readonly int Id = WidgetStatic.GetId();
    public string Name;
    public BaseWidget? Parent { get; private set; }
    public BaseWidget Window { get; private set; }
    public Window? RealWindow;

    private readonly List<BaseWidget> _children = [];

    public List<BaseWidget> Children => _children;

    public float RequiredX      {get; protected set;} = 0;
    public float RequiredY      {get; protected set;} = 0;

    public float RequiredWidth
    {
        get;
        protected set
        {
            field = value;
            if (this is SceneWidget scene && scene.CollectSizeHintOverrideStack)
                scene.SizeHintCollect.Add($"=> Width {value}\n{Environment.StackTrace}");
        }
    } = 0;

    public float RequiredHeight {
        get;
        protected set
        {
            field = value;
            if (this is SceneWidget scene && scene.CollectSizeHintOverrideStack)
                scene.SizeHintCollect.Add($"=> Height {value}\n{Environment.StackTrace}");
        }
    } = 0;
    
    public float ActualX      = 0;
    public float ActualY      = 0;
    public float ActualWidth  = 0;
    public float ActualHeight = 0;

    public float AvailableWidth  => ActualWidth - Inset.Left - Inset.Right;
    public float AvailableHeight => ActualHeight - Inset.Top - Inset.Bottom;
    
    public float ActualGlobalX { get; private set; } = 0;
    public float ActualGlobalY { get; private set; } = 0;

    public event Action? OnResize;
    public event Action? OnRepos;
    public event Action? OnActualSet;

    public bool CollectSizeHintOverrideStack = false;
    public List<string> SizeHintCollect = new();

    public Func<Vector2> CurrentSizeHint
    {
        get;
        set
        {
            field = value;

            if (!CollectSizeHintOverrideStack) return;
            //Console.WriteLine($"{Environment.StackTrace}");
            SizeHintCollect.Add($"=> Function {value}\n" + Environment.StackTrace);
        }
    }

    public float HintWidth => CurrentSizeHint().X;
    public float HintHeight => CurrentSizeHint().Y;

    public event Action<float, float>? OnLeftButtonPress;
    public event Action<float, float>? OnLeftButtonRelease;
    public event Action<float, float>? OnRightButtonPress;
    public event Action<float, float>? OnRightButtonRelease;
    public Action<ClickEvent>? OnClick;
    public Action<float, float>? OnHoverEnter;
    public Action<float, float>? OnHover;
    public Action<float, float>? OnHoverExit;
    public Action<float, float>? OnScroll;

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

    private SKRect? _absoluteClipRect;

    public SKRect AbsoluteClipRect
    {
        get => _absoluteClipRect ?? SKRect.Empty;
        private set => _absoluteClipRect = value;
    }

    public bool Enabled
    {
        get;
        set
        {
            field = value;
            RealWindow?.InvalidateFlat();
            if (this is SceneWidget sceneWidget)
                sceneWidget.InvalidateScene();
        }
    } = true;

    public bool RealEnabled()
    {
        var node = this;
        while (node != null && node.Enabled)
        {
            node = node.Parent;
        }

        return node?.Enabled ?? true;
    }

    private List<WidgetBehavior> _behaviors = new();

    public void AddBehavior(WidgetBehavior behavior)
    {
        _behaviors.Add(behavior);
        behavior.OnAttach(this);
    }

    public bool TryGetBehavior<T>(out T? behaviour)
    {
        behaviour = GetBehavior<T>();
        return behaviour is null;
    }
    
    public T GetBehavior<T>()
    {
        foreach (var behavior in _behaviors.OfType<T>())
        {
            return behavior;
        }

        return default;
    }

    public void RemoveBehavior(WidgetBehavior behavior)
    {
        behavior.OnDeattach(this);
        _behaviors.Remove(behavior);
    }
    
    public static readonly List<Func<WidgetBehavior>> DefaultBehaviors = new ();
    
    public float ActualX1 => ActualX + ActualWidth;
    public float ActualY1 => ActualY + ActualHeight;

    public List<Func<IEnumerable<ContextMenuItem>>?> Menu = new();
    
    public BaseWidget(BaseWidget? parent, Window? realWindow = null)
    {
        DefaultBehaviors.ForEach((func) =>
        {
            _behaviors.Add(func());
        });
        
        Real = this;
        Name = $"{GetType().Name}";

        ChildrenScrollOffset = new ScrollOffset();

        parent = parent?.Real;

        CurrentSizeHint = () => new Vector2(RequiredWidth, RequiredHeight);
        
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

        OnRightButtonRelease += (x, y) =>
        { 
            if (RealWindow is null || Menu is null) return;
            if (RealWindow.ContextMenu is null) return;
            RealWindow.ContextMenu.Show(x, y, AssembleMenu());
        };

        OnHoverEnter += (_, _) => HoveredNow = true;
        OnHoverExit += (_, _) => HoveredNow = false;

        OnClick += e =>
        {
            if (e.Button == MouseButton.Left)
                HeldNow = e.IsPress;
            if (e.IsPress)
            {
                switch (e.Button)
                {
                    case MouseButton.Left:
                        OnLeftButtonPress?.Invoke(e.Position.X, e.Position.Y);
                        break;
                    case MouseButton.Right:
                        OnRightButtonPress?.Invoke(e.Position.X, e.Position.Y);
                        break;
                }
            }
            else
            {
                switch (e.Button)
                {
                    case MouseButton.Left:
                        OnLeftButtonRelease?.Invoke(e.Position.X, e.Position.Y);
                        break;
                    case MouseButton.Right:
                        OnRightButtonRelease?.Invoke(e.Position.X, e.Position.Y);
                        break;
                }
            }
        };
        
        Parent?.AddChild(this);
    }

    public List<ContextMenuItem> AssembleMenu()
    {
        var list = new List<ContextMenuItem>();

        foreach (var func in Menu)
        {
            if (func == null) continue;
            list.AddRange(func());
            list.Add(new ContextMenuItem("", IsSeparator:true));
        }

        return list;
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

    public event Action<Window>? OnWindowChange;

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
        (this as SceneWidget)?.InvalidateScene();
        OnWindowChange?.Invoke(RealWindow!);
    }

    private void ResolveParents()
    {
        Window = Parent!.Window;
        RealWindow = Parent!.RealWindow;
        ZIndex = Parent!.PeakZ() + 1;
        foreach (var child in Children)
            child.ResolveParents();
    }

    public int PeakZ()
    {
        if (Children.Count == 0) return ZIndex;
        return Children.Max((wdg) =>
        {
            if (wdg.Id == Id) throw new InvalidOperationException($"Somehow child {wdg} has parent as itself: {wdg.Id} {Id}");
            return wdg.PeakZ();
        });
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
        var htResult = Hittest(RealWindow.Mouse.X, RealWindow.Mouse.Y);
        if (!htResult && HoveredNow)
        {
            HoveredNow = false;
            OnHoverExit?.Invoke(RealWindow.Mouse.X, RealWindow.Mouse.Y);
        } else if (HoveredNow && htResult)
        {
            HoveredNow = true;
            OnHoverEnter?.Invoke(RealWindow.Mouse.X, RealWindow.Mouse.Y);
        }
        OnActualSet?.Invoke();
    }

    private void RebuildGlobal()
    {
        ActualGlobalX = (Parent?.ActualGlobalX ?? 0) + ActualX + ScrolledX;
        ActualGlobalY = (Parent?.ActualGlobalY ?? 0) + ActualY + ScrolledY;
        
        var globalClip = new SKRect(
            MathF.Round(ActualGlobalX),
            MathF.Round(ActualGlobalY),
            MathF.Round(ActualGlobalX + ActualWidth),
            MathF.Round(ActualGlobalY + ActualHeight)
        );
        
        if (Parent?.AbsoluteClipRect is { } parentClip)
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

    public event Action? OnDispose;
    
    public virtual void Dispose()
    {
        Alive = false;
        Parent?.RemoveChild(this);
        RealWindow?.InvalidateFlat();
        OnDispose?.Invoke();
        OnDispose = null;
        OnActualSet = null;
        OnRepos = null;
        OnResize = null;
    }
    
    protected virtual bool CanAddChild(BaseWidget child)
        => true;

    public BaseWidget? PeakX1Child { get; private set; }
    public BaseWidget? PeakY1Child { get; private set; }

    private bool _plannedScrollRebuild = false;

    private void LazyScrollRebuild()
    {
        if (_plannedScrollRebuild) return;

        _plannedScrollRebuild = true;
        RealWindow?.App.CallSoon(() =>
        {
            _plannedScrollRebuild = false;
            RebuildScrollBounds();
        });
    }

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
        LazyScrollRebuild();

        widget.OnResize += LazyScrollRebuild;
        widget.OnRepos += LazyScrollRebuild;
    }
    
    public (float, float) CordToLocal(float gx, float gy)
    {
        return (gx - ActualGlobalX, gy - ActualGlobalY);
    }

    private void RebuildScrollBounds()
    {
        return; 
        if (!Scrollable) return;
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

            if (y1 > curY1)
            {
                curY1 = y1;
                curY1W = child;
            }
        }
        
        PeakX1Child = curX1W;
        PeakY1Child = curY1W;
        
        (this as SceneWidget)?.InvalidateScene();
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
        
        LazyScrollRebuild();
    }

    public void SetSize(float width, float height)
    {
        RequiredWidth = width;
        RequiredHeight = height;
        OnResize?.Invoke();
        if (CollectSizeHintOverrideStack)
            SizeHintCollect.Add($"=> RSize {width}x{height}\n{Environment.StackTrace}");
    }
    
    public void SetPosition(float x, float y)
    {
        RequiredX = x;
        RequiredY = y;
        OnRepos?.Invoke();
    }

    public bool Hittest(Vector2 vec) => Hittest(vec.X, vec.Y);

    public virtual bool Hittest(float x, float y)
    {
        foreach (var b in _behaviors)
        {
            var bhv = b.HittestOverride(x, y);
            if (bhv != null)
                return bhv.Value;
        }
        return AbsoluteClipRect.Contains(x, y);
    }

    public Func<SKRect>? DrawRectOverride;

    public float ScrolledX => Parent?.ChildrenScrollOffset.X ?? 0;
    public float ScrolledY => Parent?.ChildrenScrollOffset.Y ?? 0;

    public virtual SKRect Inset => SKRect.Empty;

    public virtual SKRect DrawRect()
    {
        var inset = Inset;
        return DrawRectOverride?.Invoke() ?? new SKRect(
            MathF.Round(ActualGlobalX + inset.Left),
            MathF.Round(ActualGlobalY + inset.Top),
            MathF.Round(ActualGlobalX + ActualWidth - inset.Right - inset.Left),
            MathF.Round(ActualGlobalY + ActualHeight - inset.Bottom - inset.Top)
        );
    }

    public bool Draw(SKCanvas canvas, SKSurface surface)
    {
        var drawRect = DrawRect();
        canvas.Save();
        if (AbsoluteClipRect.IsEmpty) return false;
        if (ClipSelf)
            canvas.ClipRect(AbsoluteClipRect);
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
        canvas.DrawRect(AbsoluteClipRect, WidgetStatic.HalfGreenDebugPaint);
        canvas.DrawRect(new SKRect(0, 0, 500, 36), WidgetStatic.RedDebugPaint);
        canvas.DrawText($"WID: {Id} NAME: {Name}", 0, curY * 12, WidgetStatic.DebugFont, WidgetStatic.WhiteDebugPaint);
        curY++;
        if (Scrollable)
        {
            canvas.DrawText(
                $"[SclCnt] ScrollX {ChildrenScrollOffset.X} Y {ChildrenScrollOffset.Y} PeakY1Id: {PeakY1Child?.Id} Cord: {PeakX1Child?.ActualY1}",
                0, curY * 12, WidgetStatic.DebugFont, WidgetStatic.WhiteDebugPaint);
            curY++;
        }

        if (Parent?.Scrollable ?? false)
        {
            canvas.DrawText(
                $"[SclChd] Y1: {ActualY1} Y {ActualY} H {ActualHeight}  InT: {AbsoluteClipRect}",
                0, curY * 12, WidgetStatic.DebugFont, WidgetStatic.WhiteDebugPaint);
            // curY++;
        }
    }
    
    protected virtual void DrawContent(SKCanvas ctx, SKSurface surface)
    { }

    public virtual string? GetDebugString()
    {
        return $"Parent: {Parent}\n" +
               $"DrawRect: {DrawRect()}\n" +
               $"ParentDR: {Parent?.DrawRect()}\n" +
               $"Window: {Window}\n" +
               $"RWindow: {RealWindow}\n" +
               $"Hint: {CurrentSizeHint()}\n";
    }
    
}