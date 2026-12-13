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
    private static readonly SKColor HintColor = SKColors.Red;
    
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
    
    private static readonly SKPaint HintFill = new()
    {
        Style = SKPaintStyle.Fill,
        Color = HintColor.WithAlpha(48),
        IsAntialias = true
    };

    private static readonly SKPaint HintStroke = new()
    {
        Style = SKPaintStyle.Stroke,
        StrokeWidth = 1.75f,
        Color = HintColor.WithAlpha(255),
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
        SKRect? clickRect = Exposable.AbsoluteClipRect;
        SKRect hintRect = new SKRect(0, 0, Exposable.HintWidth, Exposable.HintHeight);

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

        if (!hintRect.IsEmpty)
        {
            var dClick = ToDiagram(hintRect);
            ctx.DrawRect(dClick, HintFill);
            ctx.DrawRect(dClick, HintStroke);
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

                foreach (var child in new List<BaseWidget>(_mouseEvents.Children))
                    child.Dispose();

                if (Exposable is Button)
                {
                    foreach (var @delegate in ((Button)Exposable).GetCommandAction().GetInvocationList())
                    {
                        var btn = new Button(_mouseEvents, @delegate.Method.Name, (Action)@delegate);
                        btn.Place(PlacementConfig.Auto);
                    }
                }
            }
        }
    }

    private RectView _rv;
    
    public PropertyView(BaseWidget parent, BaseWidget? exposable) : base(parent, SKColors.Gray)
    {
        _header = new Container(this);
        _header.Place(PlacementConfig.Auto);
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
        _baseInfoLabel.Place(PlacementConfig.Auto);

        _rv = new RectView(_rects, null);
        _rv.Place(PlacementConfig.FullParent);
        
        var b = new Button(_header, "Base", () =>
        {
            _rects.Enabled = false;
            _base.Enabled = true;
            _mouseEvents.Enabled = false;
        });
        b.Place(PlacementConfig.Auto);
        
        var b1 = new Button(_header, "Events", () =>
        {
            _rects.Enabled = false;
            _base.Enabled = false;
            _mouseEvents.Enabled = true;
        });
        b1.Place(PlacementConfig.Auto);

        var b2 = new Button(_header, "Rects", () =>
        {
            _rects.Enabled = true;
            _base.Enabled = false;
            _mouseEvents.Enabled = false;
        });
        b2.Place(PlacementConfig.Auto);
        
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
    public event Action<BaseWidget?>? SelectHover;
    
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

        _tree = new Container(this, SKColors.Black) {Name = "TreeviewScrollable"};
        _tree.Place(new PlacementConfig(
            PlacementValue.Fixed(0),
            PlacementValue.Auto(), 
            PlacementValue.Relative(1f), 
            PlacementValue.Relative(1f)));

        _header.ChildrenPlacementConfig.ChildDirection = Direction.Row;
        
        var lbl = new Label(_header, "Tree view");
        lbl.Place(PlacementConfig.Auto);

        var btn = new Button(_header, "Update tree", Rebuild);
        btn.Place(PlacementConfig.Auto);
        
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
            child.Dispose();
        }

        void CreateFunc(BaseWidget wdg, int level)
        {
            var lbl = new Button(_tree, $"<{wdg.GetType().Name} Id={wdg.Id} Name={wdg.Name} Tags=[{string.Join(", ", wdg.Tags)}]>", () =>
            {
                _propertyView?.Exposable = wdg;
                Select?.Invoke(wdg);
            }, fontFamily: "JetBrainsMono", backgroundIdleColor: wdg.RealEnabled() ? null: SKColors.Gray.WithAlpha(70));
            lbl.MouseEvents.OnHoverEnter += (_, _) => SelectHover?.Invoke(wdg); 
            lbl.MouseEvents.OnHoverExit += (_, _) => SelectHover?.Invoke(null);
            lbl.Place(PlacementConfig.Auto);
            lbl.PlacementConfig.X = PlacementValue.Fixed(level * 20);
        }

        CreateFunc(_treeRoot, 0);
        Collect(_treeRoot, CreateFunc);
        _rebuildProcess = false;
    }
}

public class Pager : Container
{
    public readonly Container Header;
    public readonly Container Content;

    public Pager(SceneWidget parent, SKColor? bg = null) : base(parent, bg)
    {
        Header = new Container(this);
        Header.ChildrenPlacementConfig.ChildDirection = Direction.Row;
        Header.Place(PlacementConfig.Auto);
        Content = new Container(this);
        Content.Place(new PlacementConfig
        {
            Y = PlacementValue.Auto(),
            Width = PlacementValue.Relative(1f),
            Height = PlacementValue.Relative(1f)
        });
    }

    public void GoTo(string name)
    {
        foreach (var child in Content.Children)
            child.Enabled = child.Tags.Contains($"PagerContent--{name}");
    }

    public Container CreatePage(string name)
    {
        var cnt = new Container(Content);
        cnt.Place(PlacementConfig.FullParent);
        cnt.Enabled = Content.Children.Count == 1;
        cnt.Tags.Add($"PagerContent--{name}");
        var btn = new Button(Header, name, () => GoTo(name));
        btn.Place(PlacementConfig.Auto);
        return cnt;
    }
}

public class WindowDebugBehavior : IWindowBehavior
{
    private Container _realRoot = new(null, SKColors.Black) { Name = "Debug_RRoot"};
    private SceneWidget _widnowContent;
    private SceneWidget _debugContentRoot;
    private Pager? _debugContentPager;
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
            _debugContentRoot.Enabled = value;
            if (value)
            {
                _debugContentRoot.Place(PlacementConfig.Relative(0.5f, 0f, 0.5f, 1f));
                _widnowContent.Place(PlacementConfig.Relative(0f, 0f, 0.5f, 1f));
            }
            else
            {
                _debugContentRoot.Place(PlacementConfig.Relative(1f, 0f, 0.5f, 1f));
                _widnowContent.Place(PlacementConfig.FullParent);
            }
            _window?.InvalidateFlat();
            _window?.Invalidate();
        }
    }
    
    public WindowDebugBehavior()
    {
        _debugContentRoot = new SceneWidget(_realRoot)
        {
            SceneOrder = 1, Name = "Debug_ContentRoot"
        };
        _debugContentRoot.Place(PlacementConfig.Relative(0.5f, 0f, 0.5f, 1f));
        _widnowContent = new SceneWidget(_realRoot) {Name = "Debug_WinContent"};;
        _widnowContent.Place(PlacementConfig.HalfParentWidth);
        _realRoot.ChildrenPlacementConfig.Propagate = false;
        _realRoot.Real = _widnowContent;
    }
    
    public void DrawHighlight(SKCanvas canvas)
    {
        if (_selected == null) return;
        canvas.DrawRect(_selected.AbsoluteClipRect, WidgetStatic.HalfRedDebugPaint);
        canvas.DrawRect(_selected.AbsoluteClipRect, WidgetStatic.RedStrokeDebugPaint);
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
        _debugContentRoot.RealWindow = window;
        var debugCnt = new Container(_debugContentRoot);
        _debugContentPager = new Pager(debugCnt);
        _debugContentPager.Place(PlacementConfig.FullParent);
        debugCnt.Place(PlacementConfig.Relative(0f, 0f, 1f, 0.7f));
        _debugContentPager.Header.RealWindow = window;
        _debugContentPager.Content.RealWindow = window;
        
        var treePage = _debugContentPager.CreatePage("Tree");
        var settings = _debugContentPager.CreatePage("Settings");

        var lbl = new Label(settings, "Enable DebugLogger.EnabledHover") {Name = "Debug_HoverDebugSettLabel"};
        lbl.Place(PlacementConfig.Auto);
        var switchDebugHover = new Switch(settings, (v) =>
        {
            DebugLogger.EnabledHover = v;
            lbl.Text = $"Enable DebugLogger.EnabledHover {v}";
        }) {Name = "Debug_HoverDebugSettSwitch"};
        switchDebugHover.Place(PlacementConfig.Auto);

        foreach (var wnd in Window.Windows)
        {
            var lbl1 = new Label(settings, $"---{wnd}---\nContext: {wnd.SurfaceBridge.GetType()}\nIsGpu SB: {wnd.SurfaceBridge.IsGPU()}\nIsEachFrameCall SB: {wnd.SurfaceBridge.IsEachFrameCall()}\nDebug") {Name = $"Debug_DebugEnableLabel--{wnd}"};
            lbl1.Place(PlacementConfig.Auto);
            var switchDebug = new Switch(settings, (v) =>
            {
                wnd.Debug = v;
            }) {Name = $"Debug_DebugEnableSwitch--{wnd}"};
            switchDebug.Place(PlacementConfig.Auto);
            
            if (wnd.SurfaceBridge.IsGPU()) 
            { 
                var cleanupBtn = new Button(settings, "PurgeUnlockedResources", () =>
                {
                    wnd.SurfaceBridge.GetContext()?.PurgeUnlockedResources(false);
                });
                cleanupBtn.Place(PlacementConfig.Auto);
                var cleanup1Btn = new Button(settings, "PurgeResources (!)", () =>
                {
                    wnd.SurfaceBridge.GetContext()?.PurgeResources();
                });
                cleanup1Btn.Place(PlacementConfig.Auto);
                var cleanup2Btn = new Button(settings, "SkiaSharp.SKGraphics.PurgeAllCaches",
                    SKGraphics.PurgeAllCaches);
                cleanup2Btn.Place(PlacementConfig.Auto);
            }
        }
        
        var cleanup3Btn = new Button(settings, "Collect GC",
            GC.Collect);
        cleanup3Btn.Place(PlacementConfig.Auto);

        window.Render += DrawHighlight;
        
        _propertyView = new PropertyView(_debugContentRoot, oldRootWidget) {Name = $"Debug_DebugPropView"};
        _propertyView.Place(PlacementConfig.Relative(0f, 0.7f, 1f, 0.3f));
        _tree = new Tree(treePage, _realRoot, _propertyView) {Name = "Debug_Treeview"};
        _tree.Place(PlacementConfig.FullParent);
        _tree.SelectHover += (wdg) =>
        {
           // _selected = wdg;
        };
        
        _tree.LazyRebuild();
        _widnowContent.OnSceneRebuild += _tree.LazyRebuild;

        _expanded = false;

        window.KeyboardPress += (kb, key) =>
        {
            if (key == Key.F12)
                _expanded = !_expanded;
        };

        var gcStats = _debugContentPager.CreatePage("Memory");
        var gcStatsLbl = new Label(gcStats, "");
        gcStatsLbl.Place(PlacementConfig.FullParent);

        void UpdateGcStats()
        {
            gcStatsLbl.Text = "";
            window.CallAfter(UpdateGcStats, 1f);
        }
        UpdateGcStats();
    }
    
    public void BeforeSceneRebuild(Window window) {}

    public void OnSceneRebuild(Window window)
    { }
    public void BeforeFlatChange(Window window) {}

    public void OnFlatChange(Window window)
    { }
}