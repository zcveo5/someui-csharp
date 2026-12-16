using System;
using System.Collections.Generic;
using System.Linq;
using SkiaSharp;

namespace someui;

public enum PlacementType : int
{
    Fixed = 0,
    Auto = 1,
    Relative = 2,
    FromRequired = 3,
    Disabled = 4,
}

public struct PlacementValue(PlacementType type, float value = 0)
{
    public PlacementType Type = type;
    public float Value = value;
    
    public override string ToString() => $"{GetType()}(type={Type} value={Value})";

    public static PlacementValue Fixed(float value)
        => new(PlacementType.Fixed, value);

    public static PlacementValue Auto()
        => new(PlacementType.Auto);

    public static PlacementValue Relative(float value)
        => new(PlacementType.Relative, value);
}

public enum HoriAnchor : int
{
    Left = 0,
    Center = 1,
    Right = 2
}

public enum VertAnchor : int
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
            X = PlacementValue.Fixed(0),
            Y = PlacementValue.Fixed(0),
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
    public override string ToString() => $"{GetType()}(x={X} y={Y} width={Width} height={Height})";
}

public struct Margins
{
    public float Left;
    public float Top;
    public float Right;
    public float Bottom;
}

public enum Direction
{
    Column = 0,
    Row = 1
}

public struct ChildrenPlacementConfig()
{
    public Direction ChildDirection = Direction.Column;
    public float Gap = 0;
    public Margins Margins = new Margins {};
    public bool Propagate = true;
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
    
    public ChildrenPlacementConfig ChildrenPlacementConfig = new()
    {
        ChildDirection = Direction.Column,
        Gap = 2f,
        Margins = new Margins() {  }
    };
    public IEnumerable<SceneWidget> SceneChildren
        => Children.Cast<SceneWidget>();

    public void Place(PlacementConfig? config = null)
    {
        if (config is not null)
            PlacementConfig = config.Value;
        InvalidateScene();
    }

    protected override bool CanAddChild(BaseWidget child)
        => child is SceneWidget;

    public virtual (float?, float?, float, float, float) ResolvePlace(SceneWidget child, float auto)
    {
        var availableWidth = ActualWidth - ChildrenPlacementConfig.Margins.Left - ChildrenPlacementConfig.Margins.Right;
        var availableHeight = ActualHeight - ChildrenPlacementConfig.Margins.Top - ChildrenPlacementConfig.Margins.Bottom;
        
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
            case PlacementType.Auto:
            default:
                width = child.HintWidth;
                break;
        }
        
        switch (placement.Height.Type)
        {
            case PlacementType.Fixed:
                height = placement.Height.Value;
                break;
            case PlacementType.Relative:
                height = availableHeight * placement.Height.Value - auto;
                break;
            case PlacementType.Auto:
            default:
                height = child.HintHeight;
                break;
        }
        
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
            default:
            {
                if (placement.X.Type == PlacementType.Auto &&
                    ChildrenPlacementConfig.ChildDirection == Direction.Row)
                {
                    if (placement.HoriAnchor != HoriAnchor.Left)
                    {
                        x = placement.HoriAnchor switch
                        {
                            HoriAnchor.Center => ActualWidth / 2 - width / 2,
                            HoriAnchor.Right => ActualWidth - width,
                            _ => 0
                        };
                    }
                    else
                    {
                        x = auto;
                        auto += width + ChildrenPlacementConfig.Gap;
                    }
                }
                else
                {
                    x = 0;
                }
                break;
            }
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
            default:
            {
                if (placement.Y.Type == PlacementType.Auto &&
                    ChildrenPlacementConfig.ChildDirection == Direction.Column &&
                    placement.VertAnchor == VertAnchor.Top)
                {
                    y = auto;
                    auto += height + ChildrenPlacementConfig.Gap;
                } else if (placement.VertAnchor != VertAnchor.Top)
                {
                    y = placement.VertAnchor switch
                    {
                        VertAnchor.Center => ActualHeight / 2 - height / 2,
                        VertAnchor.Bottom => ActualHeight - height,
                        _ => 0
                    };
                    
                }
                break;
            }
        }
        
        //Console.WriteLine($"Id: {Id} -> {child.Id} {this} {child}: {x} {y} {width} {height} {ActualWidth} {ActualHeight}");

        return (x + ChildrenPlacementConfig.Margins.Left, y + ChildrenPlacementConfig.Margins.Top, width, height, auto);
    }

    public virtual void Measure()
    {
        float childrenTotalWidth = ChildrenPlacementConfig.Margins.Left + ChildrenPlacementConfig.Margins.Right;
        float childrenTotalHeight = ChildrenPlacementConfig.Margins.Top + ChildrenPlacementConfig.Margins.Bottom;

        //Console.WriteLine($"{this} Measure!");
        
        foreach (var child in SceneChildren)
        {
            if (!child.RealEnabled()) continue;            
            if (ChildrenPlacementConfig.Propagate)
                child.Measure();
            
            //Console.WriteLine($"    {child} - {child.RequiredWidth}x{child.RequiredHeight}");

            var hint = child.CurrentSizeHint();
            
            if (ChildrenPlacementConfig.ChildDirection == Direction.Column)
            {
                childrenTotalHeight += child.HintHeight + ChildrenPlacementConfig.Gap;
                childrenTotalWidth = Math.Max(childrenTotalWidth, hint.X);
            }
            else
            {
                childrenTotalWidth += child.HintWidth + ChildrenPlacementConfig.Gap;
                childrenTotalHeight = Math.Max(childrenTotalHeight, hint.Y);
            }
        }
        
        if (!ChildrenPlacementConfig.Propagate || Children.Count <= 0)
        {
            //Console.WriteLine($"End measure: {RequiredWidth}x{RequiredHeight}");   
            return;
        }
        //Console.WriteLine($"End measure: {childrenTotalWidth}x{childrenTotalHeight}");
        RequiredWidth = childrenTotalWidth + ChildrenPlacementConfig.Margins.Left +
                        ChildrenPlacementConfig.Margins.Right;
        RequiredHeight = childrenTotalHeight + ChildrenPlacementConfig.Margins.Top +
                         ChildrenPlacementConfig.Margins.Bottom;
    }

    public event Action? OnSceneRebuild;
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
            if (current._dirtySubtree)
                break;
            current._dirtySubtree = true;
            current = current.Parent as SceneWidget;
        }
    
        if (Parent == null)
            RealWindow?.InvalidateScene();
        else
            (Window as SceneWidget)?.RealWindow?.InvalidateScene();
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
    
            // Вызываем OnSceneRebuild только если сам этот узел был помечен как dirty
            if (selfNeedsRebuild)
                OnSceneRebuild?.Invoke();
    
            if (ChildrenPlacementConfig.Propagate)
            {
                Measure();
                if (Parent == null)
                {
                    SetActualSizes(0, 0, HintWidth, HintHeight);
                    RealWindow?.SetSize((int)HintWidth, (int)HintHeight);
                }
            }
            else if (Parent == null)
            {
                SetActualSizes(0, 0, HintWidth, HintHeight);
            }
    
            float auto = 0;
            foreach (var child in SceneChildren.OrderBy(wdg => wdg.SceneOrder))
            {
                bool childHasDirtySubtree = child._dirtySelf || child._dirtySubtree;
    
                if (child.ChildrenPlacementConfig.Propagate)
                    child.Measure();
    
                var (nx, ny, nw, nh, nAuto) = ResolvePlace(child, auto);
                auto = nAuto;
    
                var targetX = nx ?? child.ActualX;
                var targetY = ny ?? child.ActualY;
                bool geometryChanged = targetX != child.ActualX || targetY != child.ActualY ||
                                       nw != child.ActualWidth || nh != child.ActualHeight;
                
                Console.WriteLine($"{child}: {targetX} {nx == null} {ChildrenPlacementConfig.Margins.Left}");
    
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

    public override string? GetDebugString()
    {
        return base.GetDebugString() ?? "" + $"Scene ord: {SceneOrder}\n";
    }
}