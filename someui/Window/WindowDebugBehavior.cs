using System;
using System.Collections.Generic;
using Silk.NET.Input;
using SkiaSharp;

namespace someui;

public class RectView : SceneWidget
{
    private static readonly SKColor ParentColor = new(0xA8, 0x55, 0xF7);    // фиолетовый — родитель
    private static readonly SKColor DrawRectColor = new(0xF5, 0x9E, 0x0B);  // жёлтый — DrawRect
    private static readonly SKColor ClickableColor = new(0x22, 0xC5, 0x5E); // зелёный — ClickableZone

    private static readonly SKPathEffect DashedEffect = SKPathEffect.CreateDash([4f, 3f], 0f);

    private static readonly SKPaint CardBg = new()
    {
        Style = SKPaintStyle.Fill,
        Color = new SKColor(0x14, 0x16, 0x1D, 235),
        IsAntialias = true
    };

    private static readonly SKPaint CardBorder = new()
    {
        Style = SKPaintStyle.Stroke,
        StrokeWidth = 1f,
        Color = new SKColor(0x2E, 0x33, 0x42, 220),
        IsAntialias = true
    };

    private static readonly SKPaint ParentFill = new()
    {
        Style = SKPaintStyle.Fill,
        Color = ParentColor.WithAlpha(28),
        IsAntialias = true
    };

    private static readonly SKPaint ParentStroke = new()
    {
        Style = SKPaintStyle.Stroke,
        StrokeWidth = 1.5f,
        PathEffect = DashedEffect,
        Color = ParentColor.WithAlpha(235),
        IsAntialias = true
    };

    private static readonly SKPaint DrawFill = new()
    {
        Style = SKPaintStyle.Fill,
        Color = DrawRectColor.WithAlpha(32),
        IsAntialias = true
    };

    private static readonly SKPaint DrawStroke = new()
    {
        Style = SKPaintStyle.Stroke,
        StrokeWidth = 1.5f,
        Color = DrawRectColor.WithAlpha(250),
        IsAntialias = true
    };

    private static readonly SKPaint ClickableFill = new()
    {
        Style = SKPaintStyle.Fill,
        Color = ClickableColor.WithAlpha(48),
        IsAntialias = true
    };

    private static readonly SKPaint ClickableStroke = new()
    {
        Style = SKPaintStyle.Stroke,
        StrokeWidth = 1.75f,
        Color = ClickableColor.WithAlpha(255),
        IsAntialias = true
    };

    private static readonly SKPaint LabelPaint = new()
    {
        Color = new SKColor(0xE5, 0xE7, 0xEB),
        IsAntialias = true
    };

    private static readonly SKPaint MutedLabelPaint = new()
    {
        Color = new SKColor(0x9C, 0xA3, 0xAF),
        IsAntialias = true
    };

    private static readonly SKFont DiagramFont = new(SKTypeface.Default, 10.5f);

    public BaseWidget Exposable
    {
        get;
        set
        {
            field = value;
            RealWindow?.Invalidate();
        }
    }

    /// <summary>
    /// Пересечение AbsoluteClipRect виджета и его родителя.
    /// </summary>
    public SKRect? ClickableZone
    {
        get
        {
            var selfClip = Exposable?.AbsoluteClipRect;
            var parentClip = Exposable?.Parent?.AbsoluteClipRect;

            if (selfClip is null && parentClip is null)
                return null;

            if (selfClip is null)
                return parentClip;

            if (parentClip is null)
                return selfClip;

            var inter = SKRect.Intersect(selfClip.Value, parentClip.Value);
            return inter.IsEmpty ? null : inter;
        }
    }

    public RectView(SceneWidget parent, BaseWidget exposable) : base(parent)
    {
        Exposable = exposable;
    }

    protected override void DrawContent(SKCanvas ctx, SKSurface surface)
    {
        float w = ActualWidth;
        float h = ActualHeight;
        if (w <= 4f || h <= 4f)
            return;

        // Фон самой карточки-схемки в локальных координатах RectView
        var cardRect = new SKRoundRect(new SKRect(0f, 0f, w, h), 6f, 6f);
        ctx.DrawRoundRect(cardRect, CardBg);
        ctx.DrawRoundRect(cardRect, CardBorder);

        if (Exposable is null)
            return;

        SKRect? parentRect = Exposable.Parent?.DrawRect();
        SKRect targetRect = Exposable.DrawRect();
        SKRect? clickRect = ClickableZone;

        // Собираем общий bounding box всех прямоугольников, чтобы красиво вписать их в схему
        // Внутри DrawContent в RectView:
        static bool IsValidRect(SKRect? r) => r is { } rect && rect.Width > 0f && rect.Height > 0f;

        SKRect? union = null;
        void Include(SKRect? r)
        {
            if (!IsValidRect(r)) return;
            union = union is { } u ? SKRect.Union(u, r!.Value) : r!.Value;
        }

        Include(parentRect);
        Include(targetRect);
        Include(clickRect);

        if (union is not { } u || u.Width <= 0f || u.Height <= 0f)
            return;

        const float pad = 10f;
        const float legendHeight = 18f;
        float availW = Math.Max(1f, w - pad * 2f);
        float availH = Math.Max(1f, h - pad * 2f - legendHeight);

        float scale = Math.Min(availW / u.Width, availH / u.Height);
        float scaledW = u.Width * scale;
        float scaledH = u.Height * scale;

// Прижимаем к левому краю (с pad), а по вертикали центрируем в доступной зоне
        float offsetX = pad;
        float offsetY = pad + (availH - scaledH) * 0.5f;
        
        if (!union.HasValue)return;
        var union1 = union.Value;
        
        SKRect ToDiagram(SKRect r) => new(
            offsetX + (r.Left - union1.Left) * scale,
            offsetY + (r.Top - union1.Top) * scale,
            offsetX + (r.Right - union1.Left) * scale,
            offsetY + (r.Bottom - union1.Top) * scale
        );

        // 1. Фиолетовый — родитель
        if (parentRect is { } pRect && !pRect.IsEmpty)
        {
            var dParent = ToDiagram(pRect);
            ctx.DrawRect(dParent, ParentFill);
            ctx.DrawRect(dParent, ParentStroke);
        }

        // 2. Жёлтый — DrawRect
        if (!targetRect.IsEmpty)
        {
            var dDraw = ToDiagram(targetRect);
            ctx.DrawRect(dDraw, DrawFill);
            ctx.DrawRect(dDraw, DrawStroke);
        }

        // 3. Зелёный — ClickableZone
        if (clickRect is { } cRect && !cRect.IsEmpty)
        {
            var dClick = ToDiagram(cRect);
            ctx.DrawRect(dClick, ClickableFill);
            ctx.DrawRect(dClick, ClickableStroke);
        }

        // Компактная легенда внизу схемки
        DrawLegend(ctx, pad, h - legendHeight + 2f, w - pad * 2f);
    }

    private static void DrawLegend(SKCanvas ctx, float x, float y, float maxWidth)
    {
        DiagramFont.GetFontMetrics(out var metrics);
        float textBaseline = y - metrics.Ascent;
        float curX = x;

        DrawLegendItem(ctx, ref curX, textBaseline, ParentColor, "Parent");
        DrawLegendItem(ctx, ref curX, textBaseline, DrawRectColor, "DrawRect");
        DrawLegendItem(ctx, ref curX, textBaseline, ClickableColor, "ClickableZone");
    }

    private static void DrawLegendItem(
        SKCanvas ctx,
        ref float curX,
        float baseline,
        SKColor color,
        string text)
    {
        using var swatchPaint = new SKPaint
        {
            Style = SKPaintStyle.Fill,
            Color = color,
            IsAntialias = true
        };

        ctx.DrawRoundRect(new SKRoundRect(new SKRect(curX, baseline - 8f, curX + 8f, baseline), 2f, 2f), swatchPaint);
        curX += 11f;

        ctx.DrawText(text, curX, baseline, DiagramFont, LabelPaint);
        DiagramFont.MeasureText(text, out SKRect bounds, LabelPaint);
        curX += bounds.Width + 10f;
    }
}

public class PropertyView : Container
{
    private Container _header;
    private Container _container;
    private Container _base;
    private Container _mouseEvents;
    private Container _rects;
    private Label _baseInfoLabel;
    
    public BaseWidget? Exposable
    {
        get;
        set
        {
            field = value;
            _rv.Exposable = value;
            if (value == null)
                _baseInfoLabel.Text = "Not selected";
            else
            {
                if (Exposable == null) return;
                var r = Exposable.DrawRect().Standardized;
                var totalText = $"Widget id: {Exposable.Id}" +
                                $"\nWidget type: {Exposable.GetType()}" +
                                $"\nZIndex: {Exposable.ZIndex}" + 
                                $"\nTags: {string.Join(", ", Exposable.Tags)}" +
                                $"\nEnabled: {Exposable.Enabled}" +
                                $"\nAlive: {Exposable.Alive}";
                var wDebug = Exposable.GetDebugString();
                
                if (!string.IsNullOrEmpty(wDebug))
                    totalText += '\n' + wDebug;

                var maxKey = totalText.Split('\n').Select(line => line.Split(": ")).Select(kv => kv[0].Length).Prepend(0).Max();

                var formattedText = "";
                

                foreach (var line in totalText.Split("\n"))
                {
                    var kv = line.Split(": ");
                    if (kv.Length < 2) continue;
                    if (kv[0] == "Text" && Exposable == _baseInfoLabel) continue;
                    formattedText += kv[0] + new string(' ', maxKey - kv[0].Length) + " : " + kv[1] + "\n";
                }
                
                _baseInfoLabel.Text = formattedText;
            }
        }
    }

    private RectView _rv;
    
    public PropertyView(BaseWidget parent, BaseWidget? exposable) : base(parent, SKColors.Gray)
    {
        _header = new Container(this);
        _header.Place(PlacementConfig.Fast);
        _header.ChildrenPlacementConfig.ChildDirection = Direction.Row;
        
        _container = new Container(this);
        _container.Place(PlacementConfig.FullParent);
        _container.PlacementConfig.Y = PlacementValue.Auto();
        _base = new Container(_container) {Name = "DebugPv_Base"};
        _base.Place(PlacementConfig.FullParent);
        _base.Scrollable = true;
        _mouseEvents = new Container(_container) {Name = "DebugPv_MouseEvents"};
        _mouseEvents.Place(PlacementConfig.FullParent);
        _rects = new Container(_container) {Name = "DebugPv_Rects"};
        _rects.Place(PlacementConfig.FullParent);

        _baseInfoLabel = new Label(_base, "", fontFamily:"JetBrainsMono", fontSize:13);
        _baseInfoLabel.Place(PlacementConfig.Fast);

        _rv = new RectView(_rects, null);
        _rv.Place(PlacementConfig.FullParent);
        
        var b = new Button(_header, "Base", () =>
        {
            _rects.Enabled = false;
            _base.Enabled = true;
            _mouseEvents.Enabled = false;
        });
        b.Place(PlacementConfig.Fast);
        
        var b1 = new Button(_header, "Events", () =>
        {
            _rects.Enabled = false;
            _base.Enabled = false;
            _mouseEvents.Enabled = true;
        });
        b1.Place(PlacementConfig.Fast);

        var b2 = new Button(_header, "Rects", () =>
        {
            _rects.Enabled = true;
            _base.Enabled = false;
            _mouseEvents.Enabled = false;
        });
        b2.Place(PlacementConfig.Fast);
        
        Exposable = exposable;
    }
}


public class Tree : SceneWidget
{
    private Container _header;
    private Container _tree;
    private BaseWidget _treeRoot;
    private PropertyView? _propertyView;

    private bool _lazyScheduled = false;

    public event Action<BaseWidget> Select;
    
    public Tree(SceneWidget parent, BaseWidget treeRoot, PropertyView? propertyView) : base(parent)
    {
        _propertyView = propertyView;
        _treeRoot = treeRoot;
        _header = new Container(this, SKColors.Gray);
        _header.Place(new PlacementConfig(
            PlacementValue.Fixed(0),
            PlacementValue.Auto(), 
            PlacementValue.Relative(1f), 
            PlacementValue.Auto()));

        _tree = new Container(this, SKColors.Black);
        _tree.Place(new PlacementConfig(
            PlacementValue.Fixed(0),
            PlacementValue.Auto(), 
            PlacementValue.Relative(1f), 
            PlacementValue.Relative(1f)));

        _header.ChildrenPlacementConfig.ChildDirection = Direction.Row;
        
        var lbl = new Label(_header, "Tree view");
        lbl.Place(PlacementConfig.Fast);

        var btn = new Button(_header, "Update tree", Rebuild);
        btn.Place(PlacementConfig.Fast);
        
        Console.WriteLine($"{btn}: {btn.RealWindow}");
        
        _tree.Scrollable = true;
        
    }
    
    private void Collect(BaseWidget root, Action<BaseWidget, int> create, int level = 1)
    {
        foreach (var child in new List<BaseWidget>(root.Children))
        {
            create(child, level);
            if (child.Children.Count > 0)
                Collect(child, create, level + 1);
        }
    }

    private bool _rebuildProcess = false;
    
    public void LazyRebuild()
    {
        if (_lazyScheduled) return;
        _lazyScheduled = true;
        RealWindow?.CallAfter(() =>
        {
            _lazyScheduled = false;
            Rebuild();
        }, 0.2f);
    }
    
    public void Rebuild()
    {
        if (_rebuildProcess) return;
        _rebuildProcess = true;
        foreach (var child in new List<BaseWidget>(_tree.Children))
        {
            child.Destroy();
        }

        var createFunc = (BaseWidget wdg, int level) =>
        {
            var lbl = new Button(_tree, $"<{wdg.Name}>", () =>
            {
                _propertyView?.Exposable = wdg;
                Select.Invoke(wdg);
            }, fontFamily: "JetBrainsMono");
            lbl.Place(PlacementConfig.Fast);
            lbl.PlacementConfig.X = PlacementValue.Fixed(level * 20);
        };

        createFunc(_treeRoot, 0);
        Collect(_treeRoot, createFunc);
        _rebuildProcess = false;
    }
}
public class WindowDebugBehavior : IWindowBehavior
{
    private Container _realRoot = new(null, SKColors.Black) { Name = "Debug_RRoot"};
    private SceneWidget _debugContent;
    private SceneWidget _debugCntHeader;
    private SceneWidget _widnowContent;
    private SceneWidget debugContentRoot;
    private PropertyView _propertyView;
    private Tree _tree;
    private BaseWidget? _selected;

    private Window? _window;

    private bool _expanded
    {
        get;
        set
        {
            field = value;
            debugContentRoot.Enabled = value;
            if (value)
            {
                debugContentRoot.PlacementConfig.X.Value = 0.5f;
                _widnowContent.PlacementConfig.Width.Value = 0.5f;
            }
            else
            {
                debugContentRoot.PlacementConfig.X.Value = 1f;
                _widnowContent.PlacementConfig.Width.Value = 1f;
            }
            _window?.InvalidateScene();
        }
    }
    public WindowDebugBehavior()
    {
        debugContentRoot = new Container(_realRoot, SKColors.Gray)
        {
            SceneOrder = 1, Name = "Debug_ContentRoot"
        };
        debugContentRoot.Place(PlacementConfig.Relative(0.5f, 0f, 0.5f, 1f));
        _debugCntHeader = new Container(debugContentRoot) {Name = "Debug_CHeader"};
        _debugCntHeader.Place(PlacementConfig.Fast);
        _debugCntHeader.ChildrenPlacementConfig.ChildDirection = Direction.Row;
        _debugContent = new Container(debugContentRoot) {Name = "Debug_CContent"};
        _debugContent.Place(PlacementConfig.FullParent);
        _debugContent.PlacementConfig.Y = PlacementValue.Auto();
        _widnowContent = new SceneWidget(_realRoot) {Name = "Debug_WinContent"};;
        _widnowContent.Place(PlacementConfig.HalfParentWidth);
        _realRoot.ChildrenPlacementConfig.Propagate = false;
        _realRoot.Real = _widnowContent;
    }
    
    public void DrawHighlight(SKCanvas canvas)
    {
        if (_selected == null) return;
        canvas.DrawRect(_selected.ClickableZone, WidgetStatic.HalfRedDebugPaint);
        canvas.DrawRect(_selected.ClickableZone, WidgetStatic.RedStrokeDebugPaint);
    }
    
    public void OnAttach(Window window)
    {
        _window = window;
        //window.Debug = true;
        _realRoot.RealWindow = window;
        var oldRootWidget = window.RootWidget;
        window.RootWidget = _realRoot;
        _widnowContent.RealWindow = window;
        oldRootWidget.SetParent(_widnowContent);
        oldRootWidget.Place(PlacementConfig.FullParent);
        _debugContent.RealWindow = window;
        _debugCntHeader.RealWindow = window;

        var btn = new Button(_debugCntHeader, "Tree", () =>
        {
            _tree.Enabled = true;
        }) {Name = "Debug_MainSelectTreeview"};
        btn.Place(PlacementConfig.Fast);
        
        var btn1 = new Button(_debugCntHeader, "Settings", () =>
        {
            _tree.Enabled = false;
        }) {Name = "Debug_MainSelectSettings"};
        btn1.Place(PlacementConfig.Fast);

        var settings = new Container(_debugContent);
        settings.Place(PlacementConfig.Relative(0f, 0f, 1f, 0.7f));

        var lbl = new Label(settings, "Enable DebugLogger.EnabledHover") {Name = "Debug_HoverDebugSettLabel"};
        lbl.Place(PlacementConfig.Fast);
        var switchDebugHover = new Switch(settings, (v) =>
        {
            DebugLogger.EnabledHover = v;
            lbl.Text = $"Enable DebugLogger.EnabledHover {v}";
        }) {Name = "Debug_HoverDebugSettSwitch"};
        switchDebugHover.Place(PlacementConfig.Fast);

        foreach (var wnd in Window.Windows)
        {
            var lbl1 = new Label(settings, $"Enable debug for {wnd}") {Name = $"Debug_DebugEnableLabel--{wnd}"};
            lbl1.Place(PlacementConfig.Fast);
            var switchDebug = new Switch(settings, (v) =>
            {
                wnd.Debug = v;
            }) {Name = $"Debug_DebugEnableSwitch--{wnd}"};
            switchDebug.Place(PlacementConfig.Fast);
        }

        window.Render += DrawHighlight;
        
        _propertyView = new PropertyView(_debugContent, oldRootWidget) {Name = $"Debug_DebugPropView"};
        _propertyView.Place(PlacementConfig.Relative(0f, 0.71f, 1f, 0.3f));
        _tree = new Tree(_debugContent, _realRoot, _propertyView) {Name = $"Debug_Treeview"};
        _tree.Place(PlacementConfig.Relative(0f, 0f, 1f, 0.7f));
        _tree.Select += (wdg) =>
        {
            _selected = wdg;
            window.CallAfter(() =>
            {
                if (_selected == wdg)
                {
                    _selected = null;
                    window.Invalidate();
                }
            }, 0.5f);
        };
        
        _tree.LazyRebuild();

        debugContentRoot.PlacementConfig.X.Value = 1f;
        _widnowContent.PlacementConfig.Width.Value = 1f;

        window.KeyboardPress += (kb, key) =>
        {
            if (key == Key.F12)
                _expanded = !_expanded;
        };
    }
    
    public void BeforeSceneRebuild(Window window) {}

    public void OnSceneRebuild(Window window)
    { }
    public void BeforeFlatChange(Window window) {}

    public void OnFlatChange(Window window)
    { }
}