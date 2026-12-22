using Silk.NET.Input;
using Silk.NET.Windowing;
using SkiaSharp;
using someui.Widget;
using someui.Widget.Widgets;
using Button = someui.Widget.Widgets.Button;

namespace someui;

public record ContextMenuItem(
    string Text,
    Action? Command = null,
    bool IsSeparator = false,
    bool Enabled = true
);

public class Seperator(SceneWidget parent, SKColor color) : SceneWidget(parent)
{
    private SKPaint _paint = new SKPaint() { Color = color };

    protected override void DrawContent(SKCanvas ctx, SKSurface surface)
    {
        base.DrawContent(ctx, surface);
        
        ctx.DrawLine(0, 0, ActualWidth, 0, _paint);
    }
}

public class ContextMenu : IDisposable
{
    private readonly SilkWindow _ownerWindow;
    private readonly SilkWindow _popupWindow;
    private readonly SceneWidget _root;
    public float ItemHeight { get; set; } = 28f;
    public float MinWidth { get; set; } = 160f;
    public float Padding { get; set; } = 4f;

    public SKColor MenuBgColor { get; set; } = new(38, 38, 42);
    public SKColor BorderColor { get; set; } = new(70, 70, 78);
    public SKColor ItemHoverColor { get; set; } = new(62, 62, 70);
    public SKColor ItemHeldColor { get; set; } = new(48, 48, 54);
    public SKColor TextColor { get; set; } = SKColors.White;
    public SKColor DisabledTextColor { get; set; } = new(130, 130, 138);
    public SKColor SeparatorColor { get; set; } = new(65, 65, 72);

    private readonly SKPaint _borderPaint;

    public ContextMenu(SilkWindow ownerWindow)
    {
        _ownerWindow = ownerWindow;

        var res = SilkWindow.MakeWithRootWidget(
            title: "ContextMenu",
            width: 100,
            height: 100,
            optionsExtend: opts =>
            {
                opts.WindowBorder = WindowBorder.Hidden;
                opts.TopMost = true;
                opts.IsVisible = false;
                return opts;
            },
            headerless: false,
            windowMenu: false
        );

        res.Widget.ChildrenPlacementConfig.Margins = new Margins() { Left = 5, Top = 5, Right = 5, };

        res.Window.Propagate = true;

        _popupWindow = res.Window;
        _root = res.Widget;
        //_root.ChildrenPlacementConfig.Margins = new Margins() {Left = 2, Top = 2, Right = 2, Bottom = 2};
        _popupWindow.BgColor = MenuBgColor;

        _borderPaint = new SKPaint
        {
            Color = BorderColor,
            Style = SKPaintStyle.Stroke,
            StrokeWidth = 1f,
            IsAntialias = true
        };
        
        _popupWindow.Render += canvas =>
        {
            _borderPaint.Color = BorderColor;
            canvas.DrawRect(
                0.5f, 0.5f,
                _popupWindow.Width - 1f,
                _popupWindow.Height - 1f,
                _borderPaint
            );
        };

        _popupWindow.GetWindow().FocusChanged += focused =>
        {
            if (!focused && _popupWindow.IsVisible)
                Hide();
        };
        
        _popupWindow.KeyboardPress += (_, key) =>
        {
            if (key == Key.Escape && _popupWindow.IsVisible)
                Hide();
        };
    }

    private void OnOwnerMouseDown(SilkWindow wnd, MouseButton btn)
    {
        if (_popupWindow.IsVisible)
            Hide();
    }
    public void Show(float localX, float localY, IEnumerable<ContextMenuItem> items)
    {
        var itemList = new List<ContextMenuItem>(items);

        if (itemList.Count == 0) return;
        
        foreach (var child in new List<BaseWidget>(_root.Children))
            child.Dispose();
            
        foreach (var item in itemList)
        {
            SceneWidget? btn;
            var cfg = PlacementConfig.Auto;
            cfg.Width = PlacementValue.Relative(1f);

            if (item.IsSeparator)
            {
                btn = new Seperator(_root, SeparatorColor);
                btn.SetSize(0, 1);
            } else {
                if (item.Command != null)
                {
                    btn = new Button(
                        parent: _root,
                        text: item.Text,
                        command: () =>
                        {
                            if (!item.Enabled) return;
                            Hide();
                            item.Command?.Invoke();
                        },
                        textColor: item.Enabled ? TextColor : DisabledTextColor,
                        backgroundIdleColor: MenuBgColor,
                        backgroundHoverColor: item.Enabled ? ItemHoverColor : MenuBgColor,
                        backgroundHeldColor: item.Enabled ? ItemHeldColor : MenuBgColor,
                        borderColor: SKColor.Empty
                    )
                    {
                        VertAlign = TextVAlign.Left,
                        HoriAlign = TextHAlign.Center,
                        Enabled = true,
                        Clickable = item.Enabled,
                        Hoverable = item.Enabled
                    };
                }
                else
                {
                    btn = new Label(_root, item.Text, textColor: TextColor, backgroundColor: MenuBgColor) {
                        VertAlign = TextVAlign.Left,
                        HoriAlign = TextHAlign.Center,
                    };
                } 
            }
            btn.Place(cfg);
        }

        int winW = (int)MathF.Ceiling(_root.ActualWidth);
        int winH = (int)MathF.Ceiling(_root.ActualHeight);
        
        int screenX = (int)(_ownerWindow.X + localX);
        int screenY = (int)(_ownerWindow.Y + localY);
        
        var monitor = _ownerWindow.GetWindow().Monitor;
        if (monitor != null)
        {
            var bounds = monitor.Bounds;
            if (screenX + winW > bounds.Origin.X + bounds.Size.X)
                screenX = Math.Max(bounds.Origin.X, screenX - winW);
            if (screenY + winH > bounds.Origin.Y + bounds.Size.Y)
                screenY = Math.Max(bounds.Origin.Y, screenY - winH);
        }

        //_popupWindow.SetSize(winW, winH);
        _root.SetSize(winW, winH);
        _popupWindow.SetPosition(screenX, screenY);
        
        _popupWindow.Show();
        _popupWindow.GetWindow().Focus();
    }

    public void Hide()
    {
        if (!_popupWindow.IsVisible) return;
        _popupWindow.Hide();
    }

    public void Dispose()
    {
        _popupWindow.Dispose();
        _borderPaint.Dispose();
    }
}