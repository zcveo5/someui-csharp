using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Runtime.CompilerServices;
using Silk.NET.Input;
using Silk.NET.Windowing;
using SkiaSharp;
using someui.Animators;
using someui.Widget;
using someui.Widget.Widgets;
using Button = someui.Widget.Widgets.Button;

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
        if (parentRect == targetRect) parentRect = Exposable.Parent?.Parent?.DrawRect();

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
        DrawLegendItem(ctx, ref curX, textBaseline, HintColor, "SizeHint");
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
                    formattedText += kv[0] + new string(' ', maxKey - kv[0].Length) + " : " + kv[1] + "\n";
                }

                _baseInfoLabel.Text = formattedText;
                
                foreach (var child in new List<BaseWidget>(_base.Children).Where(child => child.Tags.Contains("Temp"))) child.Dispose();
                
                var sc = Exposable is SceneWidget;
                var scene = Exposable as SceneWidget;
                _base.CreateLabel($"IsScene: {sc}\n" +
                                $"PC:\n" +
                                $"X: {scene?.PlacementConfig.X}\n" +
                                $"Y: {scene?.PlacementConfig.Y}\n" +
                                $"W: {scene?.PlacementConfig.Width}\n" +
                                $"H: {scene?.PlacementConfig.Height}").Tags.Add("Temp");

                var path = new List<string> { Exposable.ToString() };
                var node = Exposable.Parent;
                while (node != null)
                {
                    path.Add($"{node}");
                    node = node.Parent;
                }

                path.Reverse();
                
                _base.CreateLabel($"Path:\n{string.Join(" / \n", path)}").Tags.Add("Temp");

                _base.CreateLabel($"SizeHintOverrideStack:\n{string.Join("\n", Exposable.SizeHintCollect)}").Tags.Add("Temp");

                _base.CreateButton("Check SizeHint", () => _behavior.Ask($"{Exposable.CurrentSizeHint()}")).Tags.Add("Temp");
                
                if (Exposable is IDebuggable debuggableWidget)
                {
                    var wdgDebug = _base.CreateContainer();
                    wdgDebug.Tags.Add("Temp");
                    debuggableWidget.CreateUi(wdgDebug);
                }
                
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
                else
                {
                    new Label(_mouseEvents, $"Not exposable type for events: {Exposable.GetType().Name}").Place(PlacementConfig.Auto);
                }
            }
        }
    }

    private RectView _rv;
    private WindowDebugBehavior _behavior;
    
    public PropertyView(BaseWidget parent, BaseWidget? exposable, WindowDebugBehavior behavior) : base(parent, SKColors.Gray)
    {
        _behavior = behavior;
        var resize = new Container(this);
        var resizeDrag = new DragBehaviour();
        resize.AddBehavior(resizeDrag);
        resizeDrag.Mode = DragMode.Delta;
        resizeDrag.OnDrag += (x, y) =>
        {
            Console.WriteLine($"{x} {y}");
            PlacementConfig.Y.Offset = y;
            PlacementConfig.Height.Offset = -y;

            Place();
        };
        resize.SetSize(0, 10);
        resize.Place(PlacementConfig.MakeSize(PlacementValue.Relative(1f), PlacementValue.Auto()));
        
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

public class TreeButton : Button
{
    public readonly BaseWidget Exposable;

    public TreeButton(SceneWidget parent, Tree tree, BaseWidget exposable, Action command) : base(parent, "", command)
    {
        Exposable = exposable;
        tree.Behavior.OnSelect += (wdg) => { ConfigColors(wdg == exposable ? 
            SKColors.Gray.ColorMix(50f, SKColors.Blue) : SKColors.Gray); };
        Text = $"<{exposable.GetType().Name} Id={exposable.Id} Name={exposable.Name} Tags=[{string.Join(", ", exposable.Tags)}]>";
    }
}


public class Tree : SceneWidget
{
    private WindowCreateResult? _childWindow;
    public Container TreeContainer { get; }

    private readonly BaseWidget _treeRoot;
    private readonly PropertyView? _propertyView;

    private bool _lazyScheduled = false;

    public event Action<BaseWidget> Select;
    public event Action<BaseWidget?>? SelectHover;

    public readonly WindowDebugBehavior Behavior;

    private SceneWidget header;
    
    public Tree(SceneWidget parent, BaseWidget treeRoot, PropertyView? propertyView, WindowDebugBehavior behavior) : base(parent)
    {
        Behavior = behavior;
        _propertyView = propertyView;
        _treeRoot = treeRoot;
        contentRoot = new SceneWidget(this);
        header = new Container(contentRoot, SKColors.Gray);
        header.Place(new PlacementConfig(
            PlacementValue.Fixed(0),
            PlacementValue.Auto(), 
            PlacementValue.Relative(1f), 
            PlacementValue.Auto()));

        TreeContainer = new Container(contentRoot, SKColors.Black) {Name = "TreeviewScrollable"};
        TreeContainer.Place(new PlacementConfig(
            PlacementValue.Fixed(0),
            PlacementValue.Auto(), 
            PlacementValue.Relative(1f), 
            PlacementValue.Relative(1f)));
        
        var search = new Entry(header, "", null, (value) =>
        {
            foreach (var child in TreeContainer.Children)
            {
                if (string.IsNullOrEmpty(value))
                {
                    child.Enabled = true;
                    continue;
                }
                
                if (child is not TreeButton treeButton) continue;
            
                if ((value.StartsWith("name:") && treeButton.Exposable.Name.Contains(value[5..])) || (value.StartsWith("id:") && treeButton.Exposable.Id.ToString() == value))
                    child.Enabled = true;
                else
                    child.Enabled = false;
            }
        });
        
        search.Place(PlacementConfig.Auto);
        
        contentRoot.Place(PlacementConfig.FullParent);

        header.ChildrenPlacementConfig.ChildDirection = Direction.Row;
        
        var lbl = new Label(header, "Tree view");
        lbl.Place(PlacementConfig.Auto);

        var btn = new Button(header, "Update tree", Rebuild);
        btn.Place(PlacementConfig.Auto);
        
        WindowDebugBehavior.MakeSwitch(header, "To window", SetOnWindowOrNot);
        
        TreeContainer.Scrollable = true;
        OnDispose += () => _childWindow?.Window.Dispose();

        search.SceneOrder = btn.SceneOrder + 2;
    }

    private SceneWidget contentRoot;
    private bool _curState;
    
    private void SetOnWindowOrNot(bool v)
    {
        if (v == _curState) return;
        EnsureWindow();
        if (_childWindow == null) return;
        if (v)
        {
            contentRoot.SetParent(_childWindow.Value.Widget);
            _childWindow.Value.Window.SetPosition(
                (int)(header.ActualGlobalX + RealWindow!.X),
                (int)(header.ActualGlobalY + header.ActualHeight + RealWindow!.Y));
            _childWindow.Value.Window.SetSize((int)contentRoot.ActualWidth, (int)(contentRoot.ActualHeight - header.ActualHeight));
            _childWindow.Value.Window.Show();
        }
        else
        {
            contentRoot.SetParent(this);
            _childWindow.Value.Window.Hide();
        }
        _curState = v;
    }

    private void EnsureWindow()
    {
        if (_childWindow != null) return;
        _childWindow = someui.SilkWindow.MakeWithRootWidget($"Treeview for {RealWindow}");
        _childWindow.Value.Window.Propagate = false;
        _childWindow.Value.Window.Hide();
        _childWindow.Value.Window.GetWindow().Closing += () =>
        {
            SetOnWindowOrNot(false);
            _childWindow.Value.Window.GetWindow().IsClosing = false;
            _childWindow.Value.Window.Hide();
        };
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
    private DateTime _lastCall;
    
    public void LazyRebuild()
    {
        if (_lazyScheduled || _rebuildProcess) return;
        if (_lastCall > DateTime.Now.AddSeconds(-0.5)) return;
        _lastCall = DateTime.Now;
        _lazyScheduled = true;
        someui.SilkWindow.CallAfter(() =>
        {
            //Console.WriteLine("SceneRebuild");
            _lazyScheduled = false;
            Rebuild();
        }, 0.5f);
    }
    
    public void Rebuild()
    {
        if (_rebuildProcess) return;
        _rebuildProcess = true;
        foreach (var child in new List<BaseWidget>(TreeContainer.Children))
            child.Dispose();

        void CreateFunc(BaseWidget wdg, int level)
        {
            var lbl = new TreeButton(TreeContainer, this, wdg, () =>
            {
                Behavior.Select(wdg);
            });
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

public class WindowDebugBehavior : WindowBehavior
{
    private Container _realRoot = new(null, SKColors.Black) { Name = "Debug_RRoot"};
    private SceneWidget _widnowContent;
    private SceneWidget _debugContentRoot;
    private Pager? _debugContentPager;
    private PropertyView _propertyView;
    private Tree _tree;
    private BaseWidget? _selected;

    private SilkWindow? _window;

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

    public Pager GetPager() => _debugContentPager!;
    
    public void DrawHighlight(SKCanvas canvas)
    {
        if (_selected == null) return;
        canvas.DrawRect(_selected.AbsoluteClipRect, WidgetStatic.HalfRedDebugPaint);
        canvas.DrawRect(_selected.AbsoluteClipRect, WidgetStatic.RedStrokeDebugPaint);
    }

    public event Action<BaseWidget>? OnSelect;


    public void Select(BaseWidget widget)
    {
        _propertyView?.Exposable = widget;
        OnSelect?.Invoke(widget);
    }
    
    public override void OnAttach(SilkWindow window)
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
        debugCnt.Place(new PlacementConfig(0f, 0f, 1f, PlacementValue.Fill(0.7f)));
        _debugContentPager.Header.RealWindow = window;
        _debugContentPager.Content.RealWindow = window;
        
        var treePage = _debugContentPager.CreatePage("Tree");
        var settings = _debugContentPager.CreatePage("Windows Settings & info");

        MakeSwitch(settings, "Enable DebugLogger.EnabledHover", (v) => DebugLogger.EnabledHover = v);

        settings.Scrollable = true;

        windowInfo = new Container(settings);
        var tmp = PlacementConfig.Auto;
        tmp.Width = PlacementValue.Relative(1f);
        windowInfo.Place(tmp);

        SilkWindow.OnCreate += MakeWindowInfo;

        foreach (var wnd in SilkWindow.Windows)
            MakeWindowInfo(wnd);
        
        MakeSwitch(settings, "Label Simple OW", (b) => Label.OverrideToSimple = b, description:"- Always fallback to SKFont from SKTypeface.Default with size 14\n- Draw Text without SKTextBlob");
        MakeSwitch(settings, "Label DeepDebug (blobs rel pos)", (b) => Label.DeepDebug = b);

        window.Render += DrawHighlight;
        
        _propertyView = new PropertyView(_debugContentRoot, oldRootWidget, this) {Name = $"Debug_DebugPropView"};
        _propertyView.Place(new PlacementConfig(PlacementValue.Auto(), PlacementValue.Relative(0.7f), 1f, PlacementValue.Fill(0.3f)));
        _tree = new Tree(treePage, _realRoot, _propertyView, this) {Name = "Debug_Treeview"};
        //_propertyView.SceneOrder = _tree.SceneOrder + 1;
        _tree.Place(PlacementConfig.FullParent);
        var selectionHighlight = false;
        MakeSwitch(settings, "Selection Highlight", (v) => selectionHighlight = v);
        _tree.SelectHover += (wdg) =>
        {
            if (!selectionHighlight) return;
           _selected = wdg;
        };
        
        _tree.LazyRebuild();
        _widnowContent.OnSceneRebuild += e =>
        {
            if (!e.IsSubtreeRebuild) return;
            _tree.LazyRebuild();
        };

        _expanded = true;

        window.KeyboardPress += (kb, key) =>
        {
            if (key == Key.F12)
                _expanded = !_expanded;
        };

        var gcStats = _debugContentPager.CreatePage("Resources");
        gcStats.Scrollable = true;
        
        var cleanup3Btn = new Button(gcStats, "Collect GC",
            GC.Collect);
        cleanup3Btn.Place(PlacementConfig.Auto);

        var fontsCache = new Label(gcStats, "", fontFamily:"JetBrainsMono");
        fontsCache.Place(PlacementConfig.Auto);

        void UpdateText()
        {
            var totalText = "";
            var maxKeyLen = Math.Max(8, FontManager.TypefaceCache.Select(pair => pair.Key.Length).Prepend(0).Max());
            totalText += "StoredAs" + new string(' ',  maxKeyLen - 8) + " : RealName";
            foreach (var pair in FontManager.TypefaceCache)
                totalText += $"\n{pair.Key}" + new string(' ', maxKeyLen - pair.Key.Length) + $" : {pair.Value.FamilyName}";
            totalText += $"\nLength: {FontManager.TypefaceCache.Count}";
            
            fontsCache.Text = totalText;
        }
        
        UpdateText();

        new Button(gcStats, "Update", UpdateText).Place(PlacementConfig.Auto);
        
        new Label(gcStats, "Assembly font avail", vertAlign: TextVAlign.Center, horiAlign: TextHAlign.Center)
            .Place(PlacementConfig.Auto);

        var fontResourceNames = new List<string>();

        if (!RuntimeFeature.IsDynamicCodeSupported)
        {
            // В NativeAOT без dynamic code можно глянуть хотя бы текущую сборку (или заданный список сборок),
            // без полного сканирования всех загруженных в AppDomain сборок через рефлексию.
            CollectFontResources(typeof(FontManager).Assembly, fontResourceNames);
        }
        else
        {
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (assembly.IsDynamic)
                    continue;

                CollectFontResources(assembly, fontResourceNames);
            }
        }
        
        new Label(gcStats, string.Join("\n", fontResourceNames) + $"\nLen: {fontResourceNames.Count}", vertAlign: TextVAlign.Center, horiAlign: TextHAlign.Center)
            .Place(PlacementConfig.Auto);
        
        #if false
        window.OnClick += (e) =>
        {
            if (e.Caught == null || e.IsPress || e.Button != MouseButton.Right) return;
            var menu = e.Caught.AssembleMenu();
            if (e.Caught is not TreeButton)
            {
                menu.Add(new ContextMenuItem("Inspect",
                                () =>
                                {
                                    Select(e.Caught);
                                    foreach (var wdg in _tree.TreeContainer.Children)
                                    {
                                        if (wdg is not TreeButton treeButton || treeButton.Exposable.Id != e.Caught.Id) continue;
                                        Console.WriteLine($"Selected from Inspect menu {wdg}");
                                        _tree.TreeContainer.ScrollBehaviour?.ScrollToWidget(wdg);
                                    }
                                }));
            }
            window.ContextMenu?.Show(e.Pos.X, e.Pos.Y, menu);
        };
#endif
        
        return;

        static void CollectFontResources(Assembly assembly, List<string> target)
        {
            try
            {
                foreach (string name in assembly.GetManifestResourceNames())
                {
                    if (name.EndsWith(".ttf", StringComparison.OrdinalIgnoreCase) ||
                        name.EndsWith(".otf", StringComparison.OrdinalIgnoreCase) ||
                        name.StartsWith("Fonts.", StringComparison.OrdinalIgnoreCase))
                    {
                        target.Add($"{assembly.GetName().Name}: {name}");
                    }
                }
            }
            catch (NotSupportedException)
            {
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[FontDebug] Failed to inspect assembly '{assembly.GetName().Name}': {ex.Message}");
            }
        }
    }

    private Container windowInfo;

    private void MakeWindowInfo(SilkWindow wnd)
    {
        var fbSize = wnd.GetWindow().FramebufferSize;

        var container = new Container(windowInfo, counter:true) {Enabled = false};
        wnd.OnDispose += container.Dispose;
        container.Place(PlacementConfig.Auto);
        var extBtn = new Button(windowInfo, $"{wnd}", () => container.Enabled = !container.Enabled) { VertAlign = TextVAlign.Center, HoriAlign = TextHAlign.Center, SceneOrder = container.SceneOrder - 1};
        wnd.OnDispose += extBtn.Dispose;
        extBtn.Place(new PlacementConfig(PlacementValue.Auto(),PlacementValue.Auto(), PlacementValue.Relative(1f), PlacementValue.Auto()));
        var lbl1 = new Label(container, $"Context: {wnd.SurfaceBridge.GetType()}" +
                                        $"\nIsGpu SB: {wnd.SurfaceBridge.IsGPU()}" +
                                        $"\nIsEachFrameCall SB: {wnd.SurfaceBridge.IsEachFrameCall()}" +
                                        $"\nWindow size: {wnd.Width}x{wnd.Height}" +
                                        $"\nFB size: {fbSize.X}x{fbSize.Y}" +
                                        $"\nScaling: {wnd.ScalingX}x{wnd.ScalingY}" + 
                                        $"\nSkia clip bounds: {wnd.Surface?.Canvas.DeviceClipBounds}"
                                       ) {Name = $"Debug_DebugEnableLabel--{wnd}"};
        lbl1.Place(PlacementConfig.Auto);
        MakeSwitch(container, "Window Debug", (v) => wnd.Debug = v);
        
        if (wnd.SurfaceBridge.IsGPU()) 
        { 
            MakeButton(container, "PurgeUnlockedResources", () =>
            {
                wnd.SurfaceBridge.GetContext()?.PurgeUnlockedResources(false);
            });
            MakeButton(container, "PurgeResources", () =>
            {
                wnd.SurfaceBridge.GetContext()?.PurgeResources();
            });
            MakeButton(container, "SkiaSharp.SKGraphics.PurgeAllCaches", SKGraphics.PurgeAllCaches);
        }

        if (wnd != _window)
        {
            MakeButton1(container, "Add DebugBehaviour", (btn) =>
                    {
                        btn.Dispose();
                        wnd.AddBehavior(new WindowDebugBehavior());
                    });
        }

        var state = 0;
        MakeButton1(container, $"{wnd.GetWindow().WindowBorder}", (btn) =>
        {
            state++;
            if (state > 2)
                state = 0;

            wnd.GetWindow().WindowBorder = state switch
            {
                0 => WindowBorder.Resizable,
                1 => WindowBorder.Fixed,
                2 => WindowBorder.Hidden,
                _ => wnd.GetWindow().WindowBorder
            };
            btn.Text = $"{wnd.GetWindow().WindowBorder}";
        });
        
        
        var cb = (float dt) => { };
        MakeSwitch(container, "Empty animation cb", (v) =>
        {
            if (v)
                wnd.AnimationFrame += cb;
            else
                wnd.AnimationFrame -= cb;
        });
        MakeSwitch(container, "AnimateScroll", (b) => wnd.NeedAnimateScroll = b, wnd.NeedAnimateScroll);
    }

    public Container Ask(string text)
    {
        var cnt = Ask(_window!);
        cnt.PlacementConfig.HoriAnchor = HoriAnchor.Center;
        cnt.PlacementConfig.VertAnchor = VertAnchor.Center;
        cnt.Place();
        cnt.CreateLabel(text);
        cnt.CreateButton("Ok", cnt.Dispose);
        return cnt;
    }
    
    public static Container Ask(SilkWindow window)
    {
        var overlay = new BlurContainer(window.RootWidget, SKColors.DimGray.WithAlpha(127), 12f);
        overlay.Place(PlacementConfig.FullParent);
        return overlay;
    }
    
    public static void MakeSwitch(SceneWidget parent, string title, Action<bool> setter, bool initValue = false,
        string description = "")
    {
        var container = new SceneWidget(parent);
        container.ChildrenPlacementConfig.ChildDirection = Direction.Row;
        container.Place(PlacementConfig.Auto);
        var lbl = new Label(container, title);
        if (description != "")
            lbl.Menu.Add(() => [new ContextMenuItem(description)]);
        lbl.Place(PlacementConfig.Auto);
        var @switch = new Switch(container, setter, startState:initValue);
        var lineSize = lbl.LineSize();
        @switch.SetSize(lineSize * 2, lineSize);
        var cfg = PlacementConfig.Auto;
        cfg.VertAnchor = VertAnchor.Center;
        @switch.Place(cfg);
    }

    public static void MakeButton(SceneWidget parent, string name, Action command)
    {
        var btn = new Button(parent, name, command);
        btn.Place(PlacementConfig.Auto);
    }
    
    public static Entry MakeEntry(SceneWidget parent, string name, string initV, Action<string> onEnter)
    {
        var container = new SceneWidget(parent);
        container.ChildrenPlacementConfig.ChildDirection = Direction.Row;
        container.Place(PlacementConfig.Auto);
        var lbl = new Label(container, name);
        lbl.Place(PlacementConfig.Auto);
        var entry = new Entry(container, initV, onEnter);
        var cfg = PlacementConfig.Auto;
        cfg.HoriAnchor = HoriAnchor.Right;
        cfg.VertAnchor = VertAnchor.Center;
        entry.Place(cfg);
        return entry;
    }
    
    public static void MakeButton1(SceneWidget parent, string name, Action<Button> command)
    {
        var btn = new Button(parent, name, null);
        btn.Command += () => command(btn);
        btn.Place(PlacementConfig.Auto);
    }
}