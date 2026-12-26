using System.Drawing;
using System.Numerics;
using someui.Widget;

namespace someui;

public enum PlacementType
{
    Fixed = 0,
    Auto = 1,
    Relative = 2,
    FromRequired = 3,
    Disabled = 4,
    Fill = 5,
}

public struct PlacementValue(PlacementType type, float value = 0, float offset = 0)
{
    public PlacementType Type = type;
    public float Value = value;
    public float Offset = offset;
    
    public static implicit operator PlacementValue(int value) => Fixed(value);
    public static implicit operator PlacementValue(float value) => Relative(value);
    
    public override string ToString() => $"{GetType()}(type={Type} value={Value})";

    public static PlacementValue Fixed(float value)
        => new(PlacementType.Fixed, value);

    public static PlacementValue Auto()
        => new(PlacementType.Auto);

    public static PlacementValue Relative(float value)
        => new(PlacementType.Relative, value);
    
    public static PlacementValue Fill(float value = 1f, float offset = 0f)
        => new(PlacementType.Fill, value, offset);
}

public enum HoriAnchor
{
    Left = 0,
    Center = 1,
    Right = 2
}

public enum VertAnchor
{
    Top = 0,
    Center = 1,
    Bottom = 2
}

public struct PlacementConfig(PlacementValue x, PlacementValue y, PlacementValue width, PlacementValue height, HoriAnchor horiAnchor = HoriAnchor.Left, VertAnchor vertAnchor = VertAnchor.Top)
{
    public PlacementValue X = x;
    public PlacementValue Y = y;
    public PlacementValue Width = width;
    public PlacementValue Height = height;

    public HoriAnchor HoriAnchor = horiAnchor;
    public VertAnchor VertAnchor = vertAnchor;

    public static PlacementConfig MakeSize(PlacementValue width, PlacementValue height)
    {
        return new PlacementConfig
        {
            X = PlacementValue.Auto(),
            Y = PlacementValue.Auto(),
            Width = width,
            Height = height,
        };
    }

    public static PlacementConfig Relative(float x, float y, float width, float height) => new PlacementConfig(
        PlacementValue.Relative(x), 
        PlacementValue.Relative(y), 
        PlacementValue.Relative(width),
        PlacementValue.Relative(height));

    public static PlacementConfig FullParent => Relative(0f, 0f, 1f, 1f);
    public static PlacementConfig HalfParentWidth => Relative(0f, 0f, 0.5f, 1f);
    
    public static PlacementConfig HalfParentWidth1(float x = 0f) => Relative(x, 0f, 1 - x, 1f);
    
    public static PlacementConfig HalfParentHeight(float y = 0f, float x = 0f) => Relative(x, y, 1f, 0.5f);

    public static PlacementConfig Auto => new (
        PlacementValue.Auto(), 
        PlacementValue.Auto(),
        PlacementValue.Auto(), 
        PlacementValue.Auto());

    public static PlacementConfig Fill(float fx, float fy) => new(
        PlacementValue.Auto(),
        PlacementValue.Auto(),
        PlacementValue.Fill(fx),
        PlacementValue.Fill(fy)
    );
    
    public override string ToString() => $"{GetType()}(x={X} y={Y} width={Width} height={Height})";
}

public enum Direction
{
    Column = 0,
    Row = 1
}

public struct Thickness(float left = 0, float top = 0, float right = 0, float bottom = 0)
{
    public float Left = left;
    public float Top = top;
    public float Right = right;
    public float Bottom = bottom;

    public readonly float Horizontal => Left + Right;
    public readonly float Vertical => Top + Bottom;

    public static Thickness Zero => new(0, 0, 0, 0);
    public static Thickness All(float value) => new(value, value, value, value);
    public static Thickness Symmetric(float horizontal, float vertical) =>
        new(horizontal, vertical, horizontal, vertical);

    public static Thickness operator +(Thickness a, Thickness b) =>
        new(a.Left + b.Left, a.Top + b.Top, a.Right + b.Right, a.Bottom + b.Bottom);

    public static implicit operator Thickness(RectangleF r) => new(r.Left, r.Top, r.Right, r.Bottom);

    public override string ToString()
    {
        return $"{GetType()}({Left}, {Top}, {Right}, {Bottom})";
    }
}

public record RebuildEvent(bool IsSelfRebuild, bool IsSubtreeRebuild);
  
public class SceneWidget : BaseWidget, IDebuggable
{
    public int SceneOrder
    {
        get;
        set
        {
            field = value;
            InvalidateScene();
        }
    } = 0;

    public int LastSceneOrder
    {
        get
        {
            field++;
            return field;
        }
    }

    public SceneWidget(BaseWidget? parent, Window? realWindow = null) : base(parent, realWindow)
    {
        OnResize += InvalidateScene;
        OnRepos += InvalidateScene;
        OnDispose += InvalidateScene;
        InvalidateScene();

        if (parent is SceneWidget widget)
            SceneOrder = widget.LastSceneOrder;
    }

    public PlacementConfig PlacementConfig = PlacementConfig.Relative(0f, 0f, 0f, 0f);

    public Direction ChildDirection { get; set => Set(ref field, value); } = Direction.Column;
    public Thickness ContentInset { get; set => Set(ref field, value); } = Thickness.Zero;
    public Thickness Padding      { get; set => Set(ref field, value); } = Thickness.Zero;
    public float Gap              { get; set => Set(ref field, value); } = 0;
    public bool Propagate { get; set => Set(ref field, value); } = true;
    
    public Thickness TotalInset => Padding + ContentInset;
    
    private void Set<T>(ref T target, T value)
    {
        if (EqualityComparer<T>.Default.Equals(target, value)) return;
        target = value;
        InvalidateScene();
    }

    private IEnumerable<SceneWidget> SceneChildren
        => Children.Cast<SceneWidget>();

    public void Place(PlacementConfig? config = null)
    {
        if (config is not null)
            PlacementConfig = config.Value;
        InvalidateScene();
    }

    protected override bool CanAddChild(BaseWidget child)
        => child is SceneWidget;

    private string _lastResolve = "";

    public virtual (float?, float?, float, float, float) ResolvePlace(SceneWidget child, float auto)
    {
        var inset = TotalInset;
        var availableWidth = Math.Max(0, AvailableWidth - inset.Horizontal);
        var availableHeight = Math.Max(0, AvailableHeight - inset.Vertical);
    
        var placement = child.PlacementConfig;
        float? x = null;
        float? y = null;
        float width;
        float height;
    
        switch (placement.Width.Type)
        {
            case PlacementType.Fixed:
                width = placement.Width.Value;
                break;
            case PlacementType.Relative:
                width = availableWidth * placement.Width.Value;
                break;
            case PlacementType.Fill:
                width = (ChildDirection == Direction.Row
                    ? Math.Max(0, availableWidth - auto)
                    : availableWidth) * placement.Width.Value;
                break;
            case PlacementType.Auto:
            default:
                width = child.HintWidth;
                break;
        }
        width += placement.Width.Offset;
    
        switch (placement.Height.Type)
        {
            case PlacementType.Fixed:
                height = placement.Height.Value;
                break;
            case PlacementType.Relative:
                height = availableHeight * placement.Height.Value;
                break;
            case PlacementType.Fill:
                height = (ChildDirection == Direction.Column
                    ? Math.Max(0, availableHeight - auto)
                    : availableHeight) * placement.Height.Value;
                break;
            case PlacementType.Auto:
            default:
                height = child.HintHeight;
                break;
        }
        height += placement.Height.Offset;
    
        switch (placement.X.Type)
        {
            case PlacementType.Fixed:
                x = placement.X.Value;
                break;
            case PlacementType.Relative:
                x = availableWidth * placement.X.Value;
                break;
            case PlacementType.FromRequired:
                x = child.RequiredX;
                break;
            case PlacementType.Disabled:
                x = null;
                break;
            case PlacementType.Auto:
            {
                x = 0;
                if (ChildDirection == Direction.Row)
                {
                    x = auto;
                    auto += width + Gap;
                }
                if (placement.HoriAnchor != HoriAnchor.Left)
                {
                    x += placement.HoriAnchor switch
                    {
                        HoriAnchor.Center => availableWidth / 2f - width / 2f,
                        HoriAnchor.Right => availableWidth - width,
                        _ => 0
                    };
                }
                break;
            }
            default:
                x = 0;
                break;
        }
    
        switch (placement.Y.Type)
        {
            case PlacementType.Fixed:
                y = placement.Y.Value;
                break;
            case PlacementType.Relative:
                y = availableHeight * placement.Y.Value;
                break;
            case PlacementType.FromRequired:
                y = child.RequiredY;
                break;
            case PlacementType.Disabled:
                y = null;
                break;
            case PlacementType.Auto:
            {
                y = 0;
                if (ChildDirection == Direction.Column)
                {
                    if (Parent?.Parent == null) Console.WriteLine($"{this} Root arrange A {auto} Y {y} H {height}");
                    y += auto;
                    auto += height + Gap;
                }
                if (placement.VertAnchor != VertAnchor.Top)
                {
                    y += placement.VertAnchor switch
                    {
                        VertAnchor.Center => availableHeight / 2f - height / 2f,
                        VertAnchor.Bottom => availableHeight - height,
                        _ => 0
                    };
                }
                break;
            }
            default:
                y = 0;
                break;
        }
    
        x += placement.X.Offset;
        y += placement.Y.Offset;
    
        if (!Scrollable && y.HasValue && ChildDirection == Direction.Column)
        {
            var maxHeight = availableHeight - y.Value;
            if (maxHeight > 0 && height > maxHeight)
                height = maxHeight;
        }
    
        return (
            x.HasValue ? x.Value + inset.Left : null,
            y.HasValue ? y.Value + inset.Top : null,
            width,
            height,
            auto
        );
    }
    
    public virtual void Measure()
    {
        if (!Propagate)
            return;

        var inset = TotalInset;

        if (Children.Count == 0)
        {
            RequiredWidth = inset.Horizontal;
            RequiredHeight = inset.Vertical;
            return;
        }

        float contentWidth = 0;
        float contentHeight = 0;
        int enabledCount = 0;

        foreach (var child in SceneChildren)
        {
            if (!child.RealEnabled()) continue;

            child.Measure();
            var hint = child.CurrentSizeHint();

            if (ChildDirection == Direction.Column)
            {
                contentHeight += hint.Y + Gap;
                contentWidth = Math.Max(contentWidth, hint.X);
            }
            else
            {
                contentWidth += hint.X + Gap;
                contentHeight = Math.Max(contentHeight, hint.Y);
            }
            enabledCount++;
        }

        if (enabledCount > 0)
        {
            if (ChildDirection == Direction.Column)
                contentHeight -= Gap;
            else
                contentWidth -= Gap;
        }

        RequiredWidth = contentWidth + inset.Horizontal;
        RequiredHeight = contentHeight + inset.Vertical;
    }

    public event Action<RebuildEvent>? OnSceneRebuild;
    private bool _dirtySelf = true;
    private bool _dirtySubtree = true;
    private bool _isRebuilding = false;
    
    public void InvalidateScene()
    {
        if (_isRebuilding)
            return;
    
        _dirtySelf = true;
        
        var current = Parent as SceneWidget;
        while (current != null)
        {
            current._dirtySubtree = true;
            current = current.Parent as SceneWidget;
        }
    
        if (Parent == null)
            RealWindow?.InvalidateScene();
        else
            (Parent as SceneWidget)?.RealWindow?.InvalidateScene();
    }
    
    public virtual void RebuildScene(int level = 0, bool forceDirtyFromParent = false)
    {
        bool selfNeedsRebuild = _dirtySelf || forceDirtyFromParent;
        if (!selfNeedsRebuild && !_dirtySubtree)
            return;
    
        _isRebuilding = true;
        try
        {
            OnSceneRebuild?.Invoke(new RebuildEvent(_dirtySelf, _dirtySubtree));
            
            _dirtySelf = false;
            _dirtySubtree = false;
    
            if (Propagate)
            {
                Measure();
                if (Parent == null)
                {
                    SetActualSizes(0, 0, HintWidth, HintHeight);
                    RealWindow?.Size = new Vector2((int)HintWidth, (int)HintHeight);
                }
            }
            else if (Parent == null)
            {
                Console.WriteLine($"{this} ROOT SIZESET: {HintWidth} {HintHeight}");
                SetActualSizes(0, 0, HintWidth, HintHeight);
            }
            
            if (level == 0) Console.WriteLine("==== Rebuild ====");
    
            float auto = 0;
            foreach (var child in SceneChildren.OrderBy(wdg => wdg.SceneOrder))
            {
                bool childHasDirtySubtree = child._dirtySelf || child._dirtySubtree;
                
                if (!child.RealEnabled()) continue;
    
                if (child.Propagate)
                    child.Measure();
    
                var (nx, ny, nw, nh, nAuto) = ResolvePlace(child, auto);
                auto = nAuto;
    
                var targetX = nx ?? child.ActualX;
                var targetY = ny ?? child.ActualY;
                bool geometryChanged = targetX != child.ActualX || targetY != child.ActualY ||
                                       nw != child.ActualWidth || nh != child.ActualHeight;
                
                child.SetActualSizes(MathF.Round(targetX), MathF.Round(targetY), MathF.Round(nw), MathF.Round(nh));
                
                //Console.WriteLine($"{new string(' ', level * 4)} {child}: {auto} {targetY} {nh} {ChildDirection}"); 
                
                bool passDirtyDown = geometryChanged || selfNeedsRebuild;
    
                if (childHasDirtySubtree || passDirtyDown)
                    child.RebuildScene(level + 1, forceDirtyFromParent: passDirtyDown);
            }
        }
        finally
        {
            _isRebuilding = false;
        }
    
        if (level == 0)
            RealWindow?.Invalidate();
    }

    public override string? GetDebugString()
    {
        return base.GetDebugString() ?? "" + $"Scene ord: {SceneOrder}\nAlignV: {PlacementConfig.VertAnchor}\nAlignH: {PlacementConfig.HoriAnchor}\n";
    }

    public void CreateUi(SceneWidget parent)
    {
        parent.CreateLabel("Resolve log\n" + _lastResolve);
        parent.CreateButton("Force rebuild", InvalidateScene);
    }
}