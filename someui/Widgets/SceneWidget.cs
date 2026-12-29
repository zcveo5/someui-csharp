using System.Drawing;
using System.Numerics;
using System.Runtime.InteropServices;
using someui.Widgets;

namespace someui.Widgets;

public enum PlacementType
{
    Fixed = 0,
    Auto = 1,
    Relative = 2,
    Disabled = 4,
    Fill = 5,
    SyncToOpposite = 6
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
  
public class SceneWidget : BaseWidget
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

    private int LastSceneOrder
    {
        get
        {
            field++;
            return field;
        }
    }

    public SceneWidget(Window window) : base(window) {}

    public SceneWidget(BaseWidget parent) : base(parent)
    {
        OnDispose += InvalidateScene;
        InvalidateScene();

        if (parent is SceneWidget widget)
            SceneOrder = widget.LastSceneOrder;
        
        Propagate = true;
    }

    public PlacementConfig PlacementConfig = PlacementConfig.Relative(0f, 0f, 0f, 0f);

    public Direction ChildDirection { get; set => Set(ref field, value); } = Direction.Column;
    public Thickness ContentInset { get; set => Set(ref field, value); } = Thickness.Zero;
    public Thickness Padding      { get; set => Set(ref field, value); } = Thickness.Zero;
    public float Gap              { get; set => Set(ref field, value); } = 0;
    public bool Propagate { get;
        set
        {
            Set(ref field, value);
            CurSizeHint = Propagate switch
            {
                true when CurSizeHint == null => FromChildSizeHint,
                false => null,
                _ => CurSizeHint
            };
        }
    }
    
    public Thickness TotalInset => Padding + ContentInset;
    
    private void Set<T>(ref T target, T value)
    {
        if (EqualityComparer<T>.Default.Equals(target, value)) return;
        target = value;
        InvalidateScene();
    }
    
    private readonly List<SceneWidget> _sceneChildren = [];

    private bool _dirtySceneChildren;

    private ReadOnlySpan<SceneWidget> GetSceneChildren()
    {
        if (!_dirtySceneChildren) return CollectionsMarshal.AsSpan(_sceneChildren);
        _sceneChildren.Clear();

        for (int i = 0; i < Children.Count; i++)
        {
            if (Children[i] is SceneWidget sw)
                _sceneChildren.Add(sw);
        }
        
        _sceneChildren.Sort(static (a, b) => a.SceneOrder.CompareTo(b.SceneOrder));

        _dirtySceneChildren = false;

        return CollectionsMarshal.AsSpan(_sceneChildren);
    }
    
    private void InvalidateSceneChildren()
    {
        if (_dirtySceneChildren) return;
        _dirtySceneChildren = true;
       InvalidateScene();
    }

    public override void AddChild(BaseWidget widget)
    {
        base.AddChild(widget);
        InvalidateSceneChildren();
    }

    public override void RemoveChild(BaseWidget widget)
    {
        base.RemoveChild(widget);
        InvalidateSceneChildren();
    }

    public void Place(PlacementConfig? config = null)
    {
        if (config is not null)
            PlacementConfig = config.Value;
        InvalidateScene();
    }

    protected override bool CanAddChild(BaseWidget child) => child is SceneWidget;

    private string _lastResolve = "";

    private (float?, float?, float, float, float) ResolvePlace(SceneWidget child, float auto)
    {
        var inset = TotalInset;
        var availableWidth = Math.Max(0, AvailableWidth - inset.Horizontal);
        var availableHeight = Math.Max(0, AvailableHeight - inset.Vertical);
    
        var placement = child.PlacementConfig;
        float? x = null;
        float? y = null;
        float width;
        float height;
    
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
            case PlacementType.SyncToOpposite:
                width = height;
                break;
            case PlacementType.Auto:
            default:
                width = child.HintWidth;
                break;
        }
        
        width += placement.Width.Offset;
    
        switch (placement.X.Type)
        {
            case PlacementType.Fixed:
                x = placement.X.Value;
                break;
            case PlacementType.Relative:
                x = availableWidth * placement.X.Value;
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
            case PlacementType.Disabled:
                y = null;
                break;
            case PlacementType.Auto:
            {
                y = 0;
                if (ChildDirection == Direction.Column)
                { 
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

    private Vector2 _measureResult;
    private Vector2 FromChildSizeHint() => _measureResult;
    
    private void Measure()
    {
        if (!Propagate)
            return;

        var inset = TotalInset;

        if (Children.Count == 0)
        {
            _measureResult = new Vector2(inset.Horizontal,inset.Vertical);
            return;
        }

        float contentWidth = 0;
        float contentHeight = 0;
        var enabledCount = 0;

        foreach (var child in GetSceneChildren())
        {
            if (!child.RealEnabled()) continue;

            child.Measure();
            var hint = child.SizeHint;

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

        _measureResult = new Vector2(contentWidth + inset.Horizontal, contentHeight + inset.Vertical);
    }
    
    private bool _dirtySelf = true;
    private bool _dirtySubtree = true;
    private bool _isRebuilding;
    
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
                SetActualSizes(0, 0, HintWidth, HintHeight);
            }
    
            float auto = 0;
            foreach (var child in GetSceneChildren())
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
}