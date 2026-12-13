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

public struct PlacementConfig(PlacementValue x, PlacementValue y, PlacementValue width, PlacementValue height)
{
    public PlacementValue X = x;
    public PlacementValue Y = y;
    public PlacementValue Width = width;
    public PlacementValue Height = height;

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


// internal enum DebugElementType
// {
//     Text = 0,
//     Point = 1,
//     Line = 2
// }
// 
// 
// internal struct DebugElement(DebugElementType type, float x, float y, SKColor color, string text="", float x1 = 0, float y1 = 0)
// {
//     public DebugElementType Type = type;
//     public float X = x;
//     public float Y = y;
//     public SKColor Color = color;
//     
//     // Options
//     
//     // Only for Text type
//     public string Text = text; 
//     
//     // Only for Line type
//     public float X1 = x1;
//     public float Y1 = y1;
// }
  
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
    
    public SceneWidget(BaseWidget? parent, Window? realWindow = null) : base(parent, realWindow)
    {
        OnResize += InvalidateScene;
        OnRepos += InvalidateScene;
        OnDispose += InvalidateScene;
        InvalidateScene();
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

    public void Place(PlacementConfig config)
    {
        PlacementConfig = config;
        InvalidateScene();
    }

    protected override bool CanAddChild(BaseWidget child)
        => child is SceneWidget;

    public virtual (float?, float?, float, float, float) ResolvePlace(SceneWidget child, float auto)
    {
        var childrenConfig = ChildrenPlacementConfig;
        var availableWidth = ActualWidth - childrenConfig.Margins.Left - childrenConfig.Margins.Right;
        var availableHeight = ActualHeight - childrenConfig.Margins.Top - childrenConfig.Margins.Bottom;
        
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
                    x = auto;
                    auto += width + ChildrenPlacementConfig.Gap;
                }
                break;
            }
        }
        
        x += childrenConfig.Margins.Left;
        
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
                    ChildrenPlacementConfig.ChildDirection == Direction.Column)
                {
                    y = auto;
                    auto += height + ChildrenPlacementConfig.Gap;
                }
                break;
            }
        }
        
        y += childrenConfig.Margins.Top;

        return (x, y, width, height, auto);
    }

    public virtual void Measure()
    {
        float childrenTotalWidth = 0;
        float childrenTotalHeight = 0;

        //Console.WriteLine($"{this} Measure!");
        
        foreach (var child in SceneChildren)
        {
            if (!child.Enabled) continue;            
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
    
        // 1. Поднимаем флаг по предкам вверх до окна, не меняя их _dirtySelf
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
    
                child.SetActualSizes(targetX, targetY, nw, nh);
    
                // 2. Пробрасываем грязное состояние ВНИЗ детям, если:
                // - у самого ребёнка изменились размеры/позиция от родителя (geometryChanged), ИЛИ
                // - текущий родитель сам перестраивался (selfNeedsRebuild)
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