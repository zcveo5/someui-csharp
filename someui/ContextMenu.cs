using System.Numerics;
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
    private readonly Window _ownerWindow;
    private readonly Window _popupWindow;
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

    public ContextMenu(Window ownerWindow)
    {
        _ownerWindow = ownerWindow;

        var res = new Window(ownerWindow.App, new WindowOptions() {ContextMenu = false});

        res.Body.ContentInset = new Thickness() { Left = 5, Top = 5, Right = 5, };
        
        res.Backend.Header = Header.Disabled;
        res.Backend.IsResizeable = false;

        _popupWindow = res;
        _root = res.Body;
        //_root.ChildrenPlacementConfig.Margins = new Margins() {Left = 2, Top = 2, Right = 2, Bottom = 2};
        //_popupWindow = MenuBgColor;

        _borderPaint = new SKPaint
        {
            Color = BorderColor,
            Style = SKPaintStyle.Stroke,
            StrokeWidth = 1f,
            IsAntialias = true
        };
        
        _popupWindow.Backend.OnRedraw += surface =>
        {
            _borderPaint.Color = BorderColor;
            surface.Canvas.DrawRect(
                0.5f, 0.5f,
                _popupWindow.Size.X - 1f,
                _popupWindow.Size.Y - 1f,
                _borderPaint
            );
        };

        _popupWindow.OnFocusChanged += focused =>
        {
            if (!focused && _popupWindow.IsVisible)
                Hide();
        };
        
        _popupWindow.OnKeyboard += (e) =>
        {
            if (e.SpecialName == "Escape" && _popupWindow.IsVisible)
                Hide();
        };
    }

    private void OnOwnerMouseDown(Window wnd, MouseButton btn)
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
        
        int screenX = (int)(_ownerWindow.Position.X + localX);
        int screenY = (int)(_ownerWindow.Position.X + localY);

        //_popupWindow.SetSize(winW, winH);
        _root.SetSize(winW, winH);
        _popupWindow.Position = new Vector2(screenX, screenY);
        
        _popupWindow.IsVisible = true;
        _popupWindow.IsFocused = true;
    }

    public void Hide()
    {
        if (!_popupWindow.IsVisible) return;
        _popupWindow.IsVisible = false;
    }

    public void Dispose()
    {
        _popupWindow.Dispose();
        _borderPaint.Dispose();
    }
}