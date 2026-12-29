using System.Numerics;
using SkiaSharp;
using someui.Widgets.Behaviours;

namespace someui.Widgets;

public static class WidgetStatic
{
    private static int _widgetId;
    
    public static int GetId()
    {
        _widgetId++;
        return _widgetId;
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

     public Vector2 ToVector2() => new (X, Y);
 }

public class BaseWidget : IDisposable
{
    public bool ClipSelf = true;
    public bool Clickable = false;
    public bool Hoverable = false;
    public bool NeedScrollEvent = false;
    public bool Scrollable
    {
        get;
        set
        {
            field = value;
            NeedScrollEvent = value;
            if (value && ScrollBehaviour == null)
                AddBehavior(new ScrollBehaviour());
        }
    } = false;

    public ScrollBehaviour? ScrollBehaviour => GetBehavior<ScrollBehaviour>();

    public bool HoveredNow;
    public bool HeldNow;
    public bool NeedZoomEvent;
    
    public ScrollOffset ChildrenScrollOffset;
    
    public readonly int Id = WidgetStatic.GetId();
    public string Name;
    public BaseWidget? Parent { get; private set; }
    public BaseWidget Window { get; private set; }
    public Window RealWindow;

    private readonly List<BaseWidget> _children = [];

    public List<BaseWidget> Children => _children;
    
    public float ActualX      = 0;
    public float ActualY      = 0;
    public float ActualWidth  = 0;
    public float ActualHeight = 0;

    public float AvailableWidth  => ActualWidth;
    public float AvailableHeight => ActualHeight;
    
    public float ActualGlobalX { get; private set; } = 0;
    public float ActualGlobalY { get; private set; } = 0;
    
    public float VisualScale { 
        get; 
        set 
        {
            field = value;
            RealWindow.Invalidate();
        } 
    } = 1f;

    public Vector2 VisualOffset
    {
        get;
        set
        {
            field = value;
            RealWindow.Invalidate();
        }
    } = Vector2.Zero;

    public event Action? OnActualSet;

    public Func<Vector2>? CurSizeHint
    {
        get;
        set
        {
            field = value;
            if (this is SceneWidget sceneWidget) sceneWidget.InvalidateScene();
        }
    }

    public Vector2 SizeHint => CurSizeHint?.Invoke() ?? Vector2.Zero;

    public float HintWidth => SizeHint.X;
    public float HintHeight => SizeHint.Y;
    
    public  Action<ClickEvent>? OnClick;
    public Action<float, float>? OnHoverEnter;
    public Action<float, float>? OnHover;
    public Action<float, float>? OnHoverExit;
    public Action<float, float>? OnScroll;
    public Action<Vector2, float>? OnZoom;

    public int ZIndex
    {
        get;
        set
        {
            field = value;
            for (var i = 0; i < _children.Count; i++)
            {
                _children[i].ZIndex = PeakZ() + 1;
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
            RealWindow.InvalidateFlat();
            if (this is SceneWidget sceneWidget)
                sceneWidget.InvalidateScene();
        }
    } = true;

    protected bool RealEnabled()
    {
        var node = this;
        while (node != null && node.Enabled)
        {
            node = node.Parent;
        }

        return node?.Enabled ?? true;
    }

    private List<WidgetBehavior>? _behaviors;

    public void AddBehavior(WidgetBehavior behavior)
    {
        _behaviors ??= [];
        _behaviors.Add(behavior);
        behavior.OnAttach(this);
    }

    public bool TryGetBehavior<T>(out T? behaviour)
    {
        behaviour = GetBehavior<T>();
        return behaviour is not null;
    }
    
    public T? GetBehavior<T>()
    {
        if (_behaviors is null) return default;
        
        foreach (var behavior in _behaviors.OfType<T>())
        {
            return behavior;
        }

        return default;
    }

    public void RemoveBehavior(WidgetBehavior behavior)
    {
        if (_behaviors is null) return;
        behavior.OnDeattach(this);
        _behaviors.Remove(behavior);
    }
    
    public float ActualX1 => ActualX + ActualWidth;
    public float ActualY1 => ActualY + ActualHeight;
    
    public BaseWidget(BaseWidget parent)
    {
        Name = $"{GetType().Name}";

        ChildrenScrollOffset = new ScrollOffset();
        
        Parent = parent;
        Window = parent.Window;
        RealWindow = parent.RealWindow;

        if (Parent != null)
            ZIndex = Parent.PeakZ() + 1;

        OnClick += e =>
        {
            if (e.Button == MouseButton.Left)
                HeldNow = e.IsPress;
        };

        Parent?.AddChild(this);
        InvalidateStyle();
    }

    public T TrackObject<T>(T obj) where T : SKObject
    {
        OnDispose += obj.Dispose;
        return obj;
    }
    
    public BaseWidget(Window window)
    {
        Name = $"{GetType()}-{Id}";
        Window = this;
        RealWindow = window;
        InvalidateStyle();
    }
    
    public WidgetStyle? Style
    {
        get;
        set
        {
            field = value;
            InvalidateStyle(); // само пересчитает этот виджет и всех его детей
        }
    }
    
    public ResolvedStyle ResolvedStyle { get; private set; }
    protected event Action<ResolvedStyle>? OnStyleUpdate;

    private void InvalidateStyle()
    {
        var parent = Parent?.ResolvedStyle ?? Theme.Default;
        
        ResolvedStyle = new ResolvedStyle
        {
            FontChain = Style?.FontChain ?? parent.FontChain,
            FontSize = Style?.FontSize ?? parent.FontSize,
            Foreground = Style?.Foreground ?? parent.Foreground,
            Accent = Style?.Accent ?? parent.Accent,
            
            Background = Style?.Background ?? SKColors.Gray,
            CornerRadius = Style?.CorderRadius ?? 5f,
        };
        
        OnStyleUpdate?.Invoke(ResolvedStyle);

        for (var i = 0; i < _children.Count; i++)
            _children[i].InvalidateStyle();

        RealWindow.Invalidate();
    }

    protected SKRect Rect => new(0, 0, ActualWidth, ActualHeight);
        
    public void RebuildGlobalTree()
    {
        RebuildGlobal();
        foreach (var child in _children)
        {
            child.RebuildGlobalTree();
        }
    }

    public event Action<Window>? OnWindowChange;

    public void SetParent(BaseWidget parent)
    {
        if (Parent?.Id == parent.Id) return;
        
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
        if (_behaviors is not null)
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
    
    public void Dispose()
    {
        if (!Alive) return;
        Alive = false;
        Parent?.RemoveChild(this);
        RealWindow.App.CallAfter(() =>
        {
            RealWindow.InvalidateFlat();
            OnDispose?.Invoke();
            OnDispose = null;
            OnActualSet = null;
            OnClick = null;
        }, TimeSpan.FromSeconds(1f));
    }
    
    protected virtual bool CanAddChild(BaseWidget child)
        => true;

    public BaseWidget? PeakX1Child { get; private set; }
    public BaseWidget? PeakY1Child { get; private set; }

    public virtual void AddChild(BaseWidget widget)
    {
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
    }
    
    public (float, float) CordToLocal(float gx, float gy) => (gx - ActualGlobalX, gy - ActualGlobalY);
    
    public virtual void RemoveChild(BaseWidget widget)
    {
        _children.Remove(widget);
        RealWindow?.InvalidateFlat();
    }

    public bool Hittest(Vector2 vec) => Hittest(vec.X, vec.Y);

    public virtual bool Hittest(float x, float y) => AbsoluteClipRect.Contains(x, y);

    public float ScrolledX => Parent?.ChildrenScrollOffset.X ?? 0;
    public float ScrolledY => Parent?.ChildrenScrollOffset.Y ?? 0;

    protected SKRect DrawRect()
    {
        return new SKRect(
            MathF.Round(ActualGlobalX),
            MathF.Round(ActualGlobalY),
            MathF.Round(ActualGlobalX + ActualWidth),
            MathF.Round(ActualGlobalY + ActualHeight)
        );
    }

    public void BeginDraw(SKCanvas canvas, SKSurface surface)
    {
        canvas.Save();

        if (AbsoluteClipRect.IsEmpty)
            return; // Restore всё равно вызовется в EndDraw

        // 1. Локальный сдвиг относительно родителя (а не от окна!)
        canvas.Translate(
            MathF.Round(ActualX + ScrolledX + VisualOffset.X),
            MathF.Round(ActualY + ScrolledY + VisualOffset.Y)
        );

        // 2. Масштабируем от центра — этот Scale останется на стеке для ВСЕХ детей
        if (MathF.Abs(VisualScale - 1f) > 0.001f)
        {
            float cx = ActualWidth * 0.5f;
            float cy = ActualHeight * 0.5f;
            canvas.Translate(cx, cy);
            canvas.Scale(VisualScale, VisualScale);
            canvas.Translate(-cx, -cy);
        }

        // 3. Клип по самому себе (тоже унаследуется детьми)
        if (ClipSelf)
        {
            var localClip = SKRect.Create(0, 0, ActualWidth, ActualHeight);
            canvas.ClipRect(localClip);
        }

        DrawContent(canvas, surface);
        // НЕ делаем здесь Restore()!
    }

    public void EndDraw(SKCanvas canvas, SKSurface surface)
    {
        if (!AbsoluteClipRect.IsEmpty)
            DrawAfterChildren(canvas, surface); // рисуется поверх детей, всё ещё со скейлом и клипом

        canvas.Restore(); // откатываем Translate, Scale и ClipSelf для следующих соседей
    }
    
    protected virtual void DrawContent(SKCanvas ctx, SKSurface surface)
    { }
    
    protected virtual void DrawAfterChildren(SKCanvas ctx, SKSurface surface)
    { }
    
}